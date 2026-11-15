// PlayerUpdate 0x26 sub 0x1 (S->C): an entity leaves the client (rewrite Phase 4 lane L11; a legacy-form model on the
// PlayerUpdateRemovePlayerWire opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RemovePlayer, PlayerUpdate 0x26 sub 0x1, S→C: despawns a character, creature or prop. Layout: <c>{u16 version,
    /// u64 guid}</c>; version 0 is the plain removal (0.589 client), version 1 adds a death / effect payload
    /// (<see cref="Tail"/> [?: its layout]). Sent by every entity stream (Game/Entities/EntityPackets.Remove and the
    /// systems' own removals); the server always sends version 0.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.RemovePlayer, Direction.ToClient)]
    public sealed class PlayerUpdateRemovePlayer : ZoneMessage
    {
        /// <summary>0 = the plain removal (the server's).</summary>
        public ushort Version { get; set; }
        public ulong Guid { get; set; }
        /// <summary>A version 1 removal's payload after the guid [?]; empty for version 0.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Version = reader.ReadU16();
            Guid = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU16(Version);
            writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}
