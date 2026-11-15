using LandmarkEmulator.Database.Character.Model;
using LandmarkEmulator.Shared.Game;

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// How equipped items look, for the login server's character list: equipment slot, model file and tint alias per
    /// item definition. Loaded from the <c>items</c> definitions (the records of the CommandBase 0x4B login list the
    /// world server sends: the captured live list and the items the server makes, <c>data/definitions/items</c>) plus
    /// <see cref="Cosmetics.Outfits"/> (world-made Char_ clothing). The world server sends the same records, so character
    /// select and in-world wear stay aligned. Moved here from LandmarkEmulator.Shared in rewrite step S5: the login
    /// server reads the definition files through this library (docs/refactor-plan.md, "Static data").
    /// </summary>
    public static class ItemAppearances
    {
        public readonly record struct Appearance(uint EquipSlot, string Model, string TintAlias);

        /// <summary>Equipped inventory container (same value as the world server's Inventory.EquippedContainer).</summary>
        public const uint EquippedContainer = 2;

        private static Dictionary<uint, Appearance> appearances = new();

        public static Appearance? Get(uint itemDefinitionId) => appearances.TryGetValue(itemDefinitionId, out Appearance a) ? a : null;

        /// <summary>Overwrite or add one look (built clothing after the definitions load).</summary>
        public static void Register(uint itemDefinitionId, uint equipSlot, string model, string tintAlias)
            => appearances[itemDefinitionId] = new Appearance(equipSlot, model ?? "", tintAlias ?? "");

        /// <summary>
        /// The looks of these item definitions (each record's equipment slot, model file and tint alias; a later record of
        /// the same id wins), then the built clothing (<see cref="RegisterBuiltClothing"/>).
        /// </summary>
        public static void Load(IEnumerable<ItemDefinitionRecord> items)
        {
            var result = new Dictionary<uint, Appearance>();
            foreach (ItemDefinitionRecord item in items)
                result[item.Id] = new Appearance(item.EquipSlotId, item.ModelFile, item.TintAlias);
            appearances = result;
            RegisterBuiltClothing();
        }

        /// <summary>
        /// World-built outfits (<see cref="Cosmetics"/>) so character select can dress them the same way the Parlor and
        /// equipment packets do in-world.
        /// </summary>
        public static void RegisterBuiltClothing()
        {
            foreach (Cosmetics.Outfit outfit in Cosmetics.Outfits)
                Register(outfit.Id, Cosmetics.OutfitEquipSlot, outfit.ModelFile, outfit.Tint);
        }

        /// <summary>
        /// Body clothing from the character's last saved equipped inventory: Char_ models only (tools and weapons are
        /// not shown on character select). Same attachment fields the Parlor's EquippedAttachmentReply uses.
        /// </summary>
        public static IEnumerable<Appearance> BodyFromEquipped(IEnumerable<CharacterItemModel> items)
        {
            foreach (CharacterItemModel item in items.Where(i => i.Container == EquippedContainer).OrderBy(i => i.Slot))
                if (Get(item.ItemDefinitionId) is { } look && look.Model.StartsWith("Char_", StringComparison.Ordinal))
                    yield return look;
        }
    }
}
