// Ability 0x27 sub 6 (S→C): a refused cast (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CastFail (0x27 sub 6, reader FUN_142d63390, handler FUN_142d79ee0): the answer to a cast the server refused. The
    /// client stops the cast's animation, clears its casting / charging state when it is this ability (+0x2a0), resets
    /// the cooldown it started for it on the hotbar (FUN_142d87d90, Abilities::CooldownSearchFunctor) and drops the
    /// pending cast (+0x478 list, matched by cast guid and hash) — where CastSuccess would have let the cooldown run.
    /// Same backtimed header as CastSuccess; body: u64 caster (+0x20), u64 cast guid (+0x28), u32 cast hash (+0x30),
    /// u32 ability (+0x38), u32 (+0x3c), u32 animation (+0x40, played when not 0), u32 (+0x44), u32 kind (+0x48; 2 on a
    /// harvest shows Harvest.CastFailMessage).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CastFail, Direction.ToClient)]
    public sealed class AbilityCastFail : AbilityMessage
    {
        public AbilityCastFail() : base(AbilitySub.CastFail) { }

        public ulong CasterGuid { get; set; }
        public ulong CastGuid { get; set; }
        public uint CastHash { get; set; }
        public uint AbilityId { get; set; }
        public uint U3C { get; set; }
        public uint AnimationId { get; set; }
        public uint U44 { get; set; }
        public uint Kind { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            CasterGuid = reader.ReadU64();
            CastGuid = reader.ReadU64();
            CastHash = reader.ReadU32();
            AbilityId = reader.ReadU32();
            U3C = reader.ReadU32();
            AnimationId = reader.ReadU32();
            U44 = reader.ReadU32();
            Kind = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(CasterGuid);
            writer.WriteU64(CastGuid);
            writer.WriteU32(CastHash);
            writer.WriteU32(AbilityId);
            writer.WriteU32(U3C);
            writer.WriteU32(AnimationId);
            writer.WriteU32(U44);
            writer.WriteU32(Kind);
        }
    }
}
