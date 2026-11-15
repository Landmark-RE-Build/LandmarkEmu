// Defs.cs: the world server's view of its definitions (rewrite step S5; docs/refactor-plan.md, "Static data"): the
// sets of the definition store by name, and the packet bodies made from them once instead of read from a capture per
// login. The kinds a module lane adds (step S6) go into that lane's part file, Defs.<Lane>.cs (pre-Phase-4 fixups),
// so no two lanes edit one file; this main file is Track D's.

namespace LandmarkEmulator.WorldServer.Game.Content
{
    /// <summary>
    /// The definitions the world runs with, read from <see cref="DefinitionStore"/> (the files of the
    /// <c>Definitions</c> settings, loaded by the start-up; a process without a start-up, such as the test runner, reads
    /// the files beside the program on first use). Systems read <c>Defs.X</c> and never parse files themselves.
    /// <para>The <c>…Body</c> members are the packet bodies the server sends as they are, made once per snapshot and
    /// shared by every session: never change them (a sender that writes per-player bytes into one clones it first, as
    /// <see cref="Props.SendTintList"/> does).</para>
    /// </summary>
    public static partial class Defs
    {
        /// <summary>The item definitions (CommandBase 0x4B records), the login list's order.</summary>
        public static DefinitionSet<ItemDefinitionRecord> Items => DefinitionStore.Current<ItemDefinitionRecord>();

        /// <summary>The captured LZ4 blocks of the item definitions (null: none, every item a literal-only block).</summary>
        public static ItemDefinitionBlockCache ItemBlocks => DefinitionStore.ItemBlocks;

        /// <summary>The goals (AchievementInitialize records), the template's order.</summary>
        public static DefinitionSet<AchievementRecord> Achievements => DefinitionStore.Current<AchievementRecord>();

        /// <summary>The prop definitions of the PropBase 0x0A list, with the reply's captured envelope.</summary>
        public static DefinitionSet<PropBaseEntry> PropBase => DefinitionStore.Current<PropBaseEntry>();

        /// <summary>The tint groups of the prop tint palette.</summary>
        public static DefinitionSet<PropTintGroup> PropTintGroups => DefinitionStore.Current<PropTintGroup>();

        /// <summary>The tints of the prop tint palette, with the palette's captured envelope.</summary>
        public static DefinitionSet<PropTintValue> PropTints => DefinitionStore.Current<PropTintValue>();

        /// <summary>The item categories (ReferenceData sub 2, the first list).</summary>
        public static DefinitionSet<ItemCategoryDefinition> ItemCategories => DefinitionStore.Current<ItemCategoryDefinition>();

        /// <summary>The item category groups (ReferenceData sub 2, the second list).</summary>
        public static DefinitionSet<ItemCategoryGroupDefinition> ItemCategoryGroups => DefinitionStore.Current<ItemCategoryGroupDefinition>();

        /// <summary>The group-to-category links (ReferenceData sub 2, the third list).</summary>
        public static DefinitionSet<ItemCategoryGroupLink> ItemCategoryGroupLinks => DefinitionStore.Current<ItemCategoryGroupLink>();

        /// <summary>The item classes (ReferenceData sub 1; an empty list, as the server has always sent it).</summary>
        public static DefinitionSet<ItemClassDefinition> ItemClasses => DefinitionStore.Current<ItemClassDefinition>();

        /// <summary>The profile definitions (ReferenceData sub 3, one opaque entry while the layout is not traced).</summary>
        public static DefinitionSet<ProfileDefinitionsBody> Profiles => DefinitionStore.Current<ProfileDefinitionsBody>();

        // ---- the loot tables (step S8; ContentTables reads them, a content override file still wins) ------------------

        /// <summary>The loot of each creature kind's kill, by its loot key.</summary>
        public static DefinitionSet<CreatureKillLoot> LootCreatureKills => DefinitionStore.Current<CreatureKillLoot>();

        /// <summary>The extra rolls of a world kill (one entry, <see cref="KillExtrasLoot.Entry"/>).</summary>
        public static DefinitionSet<KillExtrasLoot> LootKillExtras => DefinitionStore.Current<KillExtrasLoot>();

        /// <summary>The resource of a cavern kill (one entry, <see cref="CavernResourcesLoot.Entry"/>).</summary>
        public static DefinitionSet<CavernResourcesLoot> LootCavernResources => DefinitionStore.Current<CavernResourcesLoot>();

        /// <summary>The chest tables (<see cref="ChestLoot.CavernTreasure"/>, <see cref="ChestLoot.OutpostLostChest"/>).</summary>
        public static DefinitionSet<ChestLoot> LootChestTables => DefinitionStore.Current<ChestLoot>();

        /// <summary>A Lost Crystal channel's loot (one entry, <see cref="LostCrystalLoot.Entry"/>).</summary>
        public static DefinitionSet<LostCrystalLoot> LootLostCrystal => DefinitionStore.Current<LostCrystalLoot>();

        // ---- the bodies as sent (each the bytes after the opcode the zone codec writes) ------------------------------

        /// <summary>PropBase 0x0A ListReply, the prop definition list the zone-in sends (u8 sub, the captured header, the entries).</summary>
        public static byte[] PropBaseBody => DefinitionStore.Derived(nameof(PropBaseBody), () => DefinitionPackets.PropBaseList(PropBase));

        /// <summary>PropBase 0x17 AvailableTintsReply, the tint palette with its captured u64 (the sender writes the recipient's over it).</summary>
        public static byte[] PropTintPaletteBody
            => DefinitionStore.Derived(nameof(PropTintPaletteBody), () => DefinitionPackets.PropTintPalette(PropTintGroups, PropTints));

        /// <summary>ReferenceDataItemClassDefinitions as the login sends it.</summary>
        public static byte[] ItemClassesBody => DefinitionStore.Derived(nameof(ItemClassesBody), () => DefinitionPackets.ItemClasses(ItemClasses.InOrder));

        /// <summary>ReferenceDataItemCategoryDefinitions as the login sends it.</summary>
        public static byte[] ItemCategoriesBody
            => DefinitionStore.Derived(nameof(ItemCategoriesBody), () => DefinitionPackets.ItemCategories(ItemCategories, ItemCategoryGroups, ItemCategoryGroupLinks));

        /// <summary>ReferenceDataProfileDefinitions as the login sends it.</summary>
        public static byte[] ProfileDefinitionsBody => DefinitionStore.Derived(nameof(ProfileDefinitionsBody), () => DefinitionPackets.ProfileDefinitions(Profiles));
    }
}
