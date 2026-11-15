// Ability 0x27 sub 7 (S→C): a confirmed cast (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CastSuccess (Abilities 0x27 sub 7), S→C: the server confirmed a cast. Layout: <c>{header, u64 caster, u64 cast
    /// guid, u32 cast hash, u32 ability, u32 animation, u32 +0x40, u32 +0x44, bool force}</c> (the header is
    /// <see cref="AbilityMessage"/>'s). With <see cref="Force"/> (+0x48) the caster's own client takes its own-cast branch
    /// (FUN_142d7a370) and plays the ActiveTime pair again; a weapon's Release goes without it (Game.Combat.Abilities.Answer).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CastSuccess, Direction.ToClient)]
    public sealed class AbilityCastSuccess : AbilityMessage
    {
        public AbilityCastSuccess() : base(AbilitySub.CastSuccess) { }

        public ulong CasterGuid { get; set; }
        public ulong CastGuid { get; set; }
        public uint CastHash { get; set; }
        public uint AbilityId { get; set; }
        public uint AnimationId { get; set; }
        public uint U40 { get; set; }
        public uint U44 { get; set; }
        public bool Force { get; set; } = true;

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            CasterGuid = reader.ReadU64();
            CastGuid = reader.ReadU64();
            CastHash = reader.ReadU32();
            AbilityId = reader.ReadU32();
            AnimationId = reader.ReadU32();
            U40 = reader.ReadU32();
            U44 = reader.ReadU32();
            Force = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(CasterGuid);
            writer.WriteU64(CastGuid);
            writer.WriteU32(CastHash);
            writer.WriteU32(AbilityId);
            writer.WriteU32(AnimationId);
            writer.WriteU32(U40);
            writer.WriteU32(U44);
            writer.WriteBool(Force);
        }
    }
}
