// Ability 0x27 sub 5 (S→C): the end of a cast (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Abilities.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AbilityEnd (Abilities 0x27 sub 5), S→C (0.589 reader FUN_142d62d00; 0.695 reader FUN_142e00d20, handler
    /// FUN_142e17870) [P]. Layout: <c>{header, u64 cast guid, u32 cast hash, u32 ability, u64 caster}</c>. The client
    /// clears its current ability (+0x2ac) when it is this one. Sent after every confirmed cast
    /// (Game.Combat.Abilities.SendAbilityEnd).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.AbilityEnd, Direction.ToClient)]
    public sealed class AbilityAbilityEnd : AbilityMessage
    {
        public AbilityAbilityEnd() : base(AbilitySub.AbilityEnd) { }

        public ulong CastGuid { get; set; }
        public uint CastHash { get; set; }
        public uint AbilityId { get; set; }
        public ulong Caster { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            CastGuid = reader.ReadU64();
            CastHash = reader.ReadU32();
            AbilityId = reader.ReadU32();
            Caster = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(CastGuid);
            writer.WriteU32(CastHash);
            writer.WriteU32(AbilityId);
            writer.WriteU64(Caster);
        }
    }
}
