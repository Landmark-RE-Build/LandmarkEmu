// CharacterAttachment: one attachment record of a character's look (rewrite Phase 4 lane L10; written by hand in
// Game/Characters/Barbershop.cs before). Shared by CharacterCustomization 0x11C sub 4 and PlayerUpdate 0x26 sub 0x1B.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CharacterAttachmentData (0.695 record reader FUN_142c185c0) [P layout]: <c>{str model, str texture alias, str tint
    /// alias, str decal alias, u32 tint, u32 composite effect, u32 slot, u32, bool}</c>, the attachment part of
    /// EquipmentSetCharacterEquipmentSlot. Lists of them: CharacterCustomization EquippedAttachmentReply and PlayerUpdate
    /// CustomizationChange (Game.Characters.Barbershop).
    /// </summary>
    public sealed class CharacterAttachment
    {
        /// <summary>Four empty strings, four u32 and the bool.</summary>
        public const uint MinimumSize = 4 * 4 + 4 * 4 + 1;
        public string ModelName { get; set; } = "";
        public string TextureAlias { get; set; } = "";
        public string TintAlias { get; set; } = "";
        /// <summary>The decal alias (the server sends "").</summary>
        public string DecalAlias { get; set; } = "";
        public uint TintId { get; set; }
        public uint CompositeEffect { get; set; }
        /// <summary>The EquipmentSlotDefinitions slot.</summary>
        public uint Slot { get; set; }
        /// <summary>The u32 after the slot (the server sends 0).</summary>
        public uint Unknown { get; set; }
        /// <summary>The trailing bool (the server sends false).</summary>
        public bool Flag { get; set; }

        public static CharacterAttachment Read(GamePacketReader reader) => new()
        {
            ModelName = reader.ReadStr(), TextureAlias = reader.ReadStr(), TintAlias = reader.ReadStr(), DecalAlias = reader.ReadStr(),
            TintId = reader.ReadU32(), CompositeEffect = reader.ReadU32(), Slot = reader.ReadU32(), Unknown = reader.ReadU32(),
            Flag = reader.ReadBool(),
        };

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(ModelName);
            writer.WriteStr(TextureAlias);
            writer.WriteStr(TintAlias);
            writer.WriteStr(DecalAlias);
            writer.WriteU32(TintId);
            writer.WriteU32(CompositeEffect);
            writer.WriteU32(Slot);
            writer.WriteU32(Unknown);
            writer.WriteBool(Flag);
        }
    }
}
