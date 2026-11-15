// Ability 0x27 sub 8 (S→C): a channelled cast goes on (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CastContinue (0x27 sub 8; reader FUN_142e011b0, handler FUN_142e17b90) [P]: the server's "keep going" for a
    /// channelled cast. Same backtimed header as CastSuccess; body: u64 caster (+0x20), u64 cast guid (+0x28), u32 cast
    /// hash (+0x30), u32 ability (+0x38), u32 +0x3c, u32 +0x40, u32 +0x44 (not read by the handler), u32 animation
    /// (+0x48, played when not 0), u32 effect (+0x4c, caster vtable +0x4a8 when not 0), u32 (+0x50, caster vtable
    /// +0x250(0, it)), bool (+0x54: when set the caster's own client skips the rest).
    /// <para>
    /// The handler acts only while the ability is the caster's current one (ClientAbilityManager +0x2a0). For the local
    /// player it starts the global cooldown from the record's cast / recovery times, plays the ActiveTime pair (+0x940 /
    /// +0x944) and, when no channelled effect is running (+0x2b8 empty), starts the cast's ClientExecutedEffects again
    /// (FUN_142e255e0). It never resets the cast state, unlike CastSuccess / CastFail, so the channel goes on.
    /// </para>
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CastContinue, Direction.ToClient)]
    public sealed class AbilityCastContinue : AbilityMessage
    {
        public AbilityCastContinue() : base(AbilitySub.CastContinue) { }

        public ulong CasterGuid { get; set; }
        public ulong CastGuid { get; set; }
        public uint CastHash { get; set; }
        public uint AbilityId { get; set; }
        /// <summary>+0x3c, +0x40, +0x44: not read by the handler; the server sends 0.</summary>
        public uint U3c { get; set; }
        public uint U40 { get; set; }
        public uint U44 { get; set; }
        public uint AnimationId { get; set; }
        public uint EffectId { get; set; }
        public uint U50 { get; set; }
        public bool SkipOwn { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            CasterGuid = reader.ReadU64();
            CastGuid = reader.ReadU64();
            CastHash = reader.ReadU32();
            AbilityId = reader.ReadU32();
            U3c = reader.ReadU32();
            U40 = reader.ReadU32();
            U44 = reader.ReadU32();
            AnimationId = reader.ReadU32();
            EffectId = reader.ReadU32();
            U50 = reader.ReadU32();
            SkipOwn = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(CasterGuid);
            writer.WriteU64(CastGuid);
            writer.WriteU32(CastHash);
            writer.WriteU32(AbilityId);
            writer.WriteU32(U3c);
            writer.WriteU32(U40);
            writer.WriteU32(U44);
            writer.WriteU32(AnimationId);
            writer.WriteU32(EffectId);
            writer.WriteU32(U50);
            writer.WriteBool(SkipOwn);
        }
    }
}
