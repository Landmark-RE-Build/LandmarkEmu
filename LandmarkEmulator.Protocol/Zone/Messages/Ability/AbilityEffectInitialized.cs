// Ability 0x27 sub 0x1C (S→C): a buff icon on the player's bar (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Buffs.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EffectInitialized (Abilities 0x27 sub 0x1C), S→C (reader 0.589 FUN_142d64620, handler FUN_142d7b4f0 then
    /// FUN_142f2b140) [P]: adds an effect to the player's effect list (ClientPcData +0x75638), which the BuffsWidget
    /// (data source Character.AbilityEffects, FUN_142d87fe0) shows as a buff icon. Keyed by <c>{u64, u32, u32 effect
    /// id}</c> like <see cref="AbilityEffectEnd"/>; the effect id is also the icon's GUID, which the bar's cancel button
    /// sends back (<see cref="AbilityRequestCancelEffect"/>). Layout: <c>{header, u64 key, u32 key, u32 effect id, u32,
    /// u32, f32 duration, u64 caster, u32 name text, u32 description text, u32 image set, u32 good type, u32, u32 stack
    /// count, u32}</c>. Sent by Game.Combat.Buffs (the item buffs, the healing over time, the combat states), always right
    /// after an EffectStart with the same key.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.EffectInitialized, Direction.ToClient)]
    public sealed class AbilityEffectInitialized : AbilityMessage
    {
        public AbilityEffectInitialized() : base(AbilitySub.EffectInitialized) { }

        /// <summary>The key's u64: the character carrying the effect (the player).</summary>
        public ulong KeyCarrier { get; set; }
        /// <summary>The key's u32 (0 from the server).</summary>
        public uint KeyU32 { get; set; }
        public uint EffectId { get; set; }
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        /// <summary>Seconds left: the icon's countdown.</summary>
        public float Duration { get; set; }
        public ulong Caster { get; set; }
        public uint NameId { get; set; }
        public uint DescriptionId { get; set; }
        public uint ImageSetId { get; set; }
        /// <summary>The good type: 2 = always a buff.</summary>
        public uint GoodType { get; set; } = 2;
        public uint Unknown2 { get; set; }
        public uint Stacks { get; set; }
        public uint Unknown3 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            KeyCarrier = reader.ReadU64();
            KeyU32 = reader.ReadU32();
            EffectId = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Duration = reader.ReadF32();
            Caster = reader.ReadU64();
            NameId = reader.ReadU32();
            DescriptionId = reader.ReadU32();
            ImageSetId = reader.ReadU32();
            GoodType = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Stacks = reader.ReadU32();
            Unknown3 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(KeyCarrier);
            writer.WriteU32(KeyU32);
            writer.WriteU32(EffectId);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteF32(Duration);
            writer.WriteU64(Caster);
            writer.WriteU32(NameId);
            writer.WriteU32(DescriptionId);
            writer.WriteU32(ImageSetId);
            writer.WriteU32(GoodType);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Stacks);
            writer.WriteU32(Unknown3);
        }
    }
}
