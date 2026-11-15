// Ability 0x27 sub 0x24 (C→S): a client Sweep hit a character (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientTargeterFindTarget (Abilities 0x27, u16 sub 0x24; built in FUN_14354e800, written by FUN_14354c760) [P]: the
    /// client's Sweep hit a character. Body: u64 the character hit, u64 cast guid + u32 cast hash (the targeter's +0x38 /
    /// +0x40, the same pair the cast attempt carries), u32 the targeter data id (element +0x00), then 16 bytes the writer
    /// sends as zeros (packet +0x40..+0x4c, never set by FUN_14354e800).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.ClientTargeterFindTarget, Direction.ToServer)]
    public sealed class AbilityClientTargeterFindTarget : ZoneMessage
    {
        public ulong Target { get; set; }
        public ulong CastGuid { get; set; }
        public uint CastHash { get; set; }
        public uint TargeterId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Target = reader.ReadU64();
            CastGuid = reader.ReadU64();
            CastHash = reader.ReadU32();
            TargeterId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Target);
            writer.WriteU64(CastGuid);
            writer.WriteU32(CastHash);
            writer.WriteU32(TargeterId);
            writer.WriteBytes(Tail);
        }
    }
}
