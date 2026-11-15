// EquipmentBase 0xCB subs 2 and 3 (S→C): one equipment slot of a character shown or emptied (moved to the new form in
// rewrite Phase 5 wave D2, lane L10, the per-family recipe in docs/packets/recipe.md; legacy-opcode models before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Shows an item in one equipment slot of a character (e.g. the pick in the main hand). The client attaches
    /// <see cref="ModelName"/> to the character and records the item for its profile; an empty model only records it.
    /// EquipmentBase 0xCB sub 2 SetCharacterEquipmentSlot, S→C (handler FUN_142e42da0). Layout: <c>{u32 profile, u64
    /// character, u32 slot, u64 item, str, str}</c>, then the attachment record <c>{str model, str texture alias, str tint
    /// alias, str decal alias, u32 tint, u32 composite effect, u32 attachment slot, u32, bool}</c>, as in the character
    /// select payload (<see cref="CharacterAttachment"/>).
    /// <para>The model: the fields the server always sends empty are properties defaulting to that value (the two
    /// names kept with the slot record, the decal alias, the u32 after the attachment slot). <see cref="Read"/> is strict,
    /// the mirror of <see cref="Write"/>; it reads the attachment slot as sent, so <see cref="AttachmentSlot"/> is never
    /// null after it.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Equipment, EquipmentSub.SetCharacterEquipmentSlot, Direction.ToClient)]
    public class EquipmentSetCharacterEquipmentSlot : ZoneMessage
    {
        public uint ProfileId { get; set; }
        public ulong CharacterGuid { get; set; }
        /// <summary>
        /// Outer EquipmentSlotDefinitions id (reader → clear key in FUN_142e42da0 / FUN_142ebb340): 2 = main hand, 4 =
        /// feet, 5 = grappling hook, 8 = chest, 11 = off hand...
        /// </summary>
        public uint EquipSlotId { get; set; }
        public ulong ItemGuid { get; set; }
        /// <summary>The first of two names kept with the slot record; not needed to show the model (the server sends "").</summary>
        public string SlotName1 { get; set; } = "";
        /// <summary>The second name kept with the slot record (the server sends "").</summary>
        public string SlotName2 { get; set; } = "";
        public string ModelName { get; set; } = "";
        public string TextureAlias { get; set; } = "";
        public string TintAlias { get; set; } = "";
        /// <summary>The attachment's decal alias (the server sends "").</summary>
        public string DecalAlias { get; set; } = "";
        public uint TintId { get; set; }
        /// <summary>
        /// The attachment's composite effect: a weapon's ambient glow (item definition u17, e.g. 11824
        /// PFX_Weapon_Ambient_Fire_Bow_01), played on the model while it is equipped.
        /// </summary>
        public uint CompositeEffect { get; set; }
        /// <summary>
        /// Attachment record slot (+0x188): mesh attach / replace key in FUN_142ebd620. Null = same as
        /// <see cref="EquipSlotId"/>. Live NPC quivers use outer 2 with attachment 11 (trace/0695/agent-creature-quiver.md).
        /// </summary>
        public uint? AttachmentSlot { get; set; }
        /// <summary>The attachment's u32 after its slot (the server sends 0).</summary>
        public uint AttachmentUnknown { get; set; }
        /// <summary>
        /// Attachment trailing bool (+400): when true, replace an existing model-actor at <see cref="AttachmentSlot"/>
        /// (FUN_143b95650). Live weapons use false; quiver / shield use true.
        /// </summary>
        public bool ReplaceIfOccupied { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ProfileId = reader.ReadU32();
            CharacterGuid = reader.ReadU64();
            EquipSlotId = reader.ReadU32();
            ItemGuid = reader.ReadU64();
            SlotName1 = reader.ReadStr();
            SlotName2 = reader.ReadStr();
            ModelName = reader.ReadStr();
            TextureAlias = reader.ReadStr();
            TintAlias = reader.ReadStr();
            DecalAlias = reader.ReadStr();
            TintId = reader.ReadU32();
            CompositeEffect = reader.ReadU32();
            AttachmentSlot = reader.ReadU32();
            AttachmentUnknown = reader.ReadU32();
            ReplaceIfOccupied = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(ProfileId);
            writer.WriteU64(CharacterGuid);
            writer.WriteU32(EquipSlotId);
            writer.WriteU64(ItemGuid);
            writer.WriteStr(SlotName1);
            writer.WriteStr(SlotName2);
            // Attachment, as in the character select payload.
            writer.WriteStr(ModelName);
            writer.WriteStr(TextureAlias);
            writer.WriteStr(TintAlias);
            writer.WriteStr(DecalAlias);
            writer.WriteU32(TintId);
            writer.WriteU32(CompositeEffect);
            writer.WriteU32(AttachmentSlot ?? EquipSlotId);
            writer.WriteU32(AttachmentUnknown);
            writer.WriteBool(ReplaceIfOccupied);
        }
    }

    /// <summary>
    /// Empties one equipment slot of a character and removes its model. EquipmentBase 0xCB sub 3
    /// UnsetCharacterEquipmentSlot, S→C. Layout: <c>{u32 profile, u64 character, u32 slot}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.Equipment, EquipmentSub.UnsetCharacterEquipmentSlot, Direction.ToClient)]
    public class EquipmentUnsetCharacterEquipmentSlot : ZoneMessage
    {
        public uint ProfileId { get; set; }
        public ulong CharacterGuid { get; set; }
        public uint EquipSlotId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ProfileId = reader.ReadU32();
            CharacterGuid = reader.ReadU64();
            EquipSlotId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(ProfileId);
            writer.WriteU64(CharacterGuid);
            writer.WriteU32(EquipSlotId);
        }
    }
}
