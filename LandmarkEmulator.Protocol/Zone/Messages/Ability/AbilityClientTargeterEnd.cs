// Ability 0x27 sub 0x23 (C→S): a client targeter finished (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientTargeterEnd (Abilities 0x27, u16 sub 0x23; FUN_14354d570, written by FUN_14354c520) [P]: a client targeter
    /// finished (its duration ran out, or a Sweep / Block met a blocking character). Body: u64 cast guid, u32 cast hash,
    /// u32 targeter data id. Sent once per targeter (guarded by targeter +0x60).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.ClientTargeterEnd, Direction.ToServer)]
    public sealed class AbilityClientTargeterEnd : ZoneMessage
    {
        public ulong CastGuid { get; set; }
        public uint CastHash { get; set; }
        public uint TargeterId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            CastGuid = reader.ReadU64();
            CastHash = reader.ReadU32();
            TargeterId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(CastGuid);
            writer.WriteU32(CastHash);
            writer.WriteU32(TargeterId);
        }
    }
}
