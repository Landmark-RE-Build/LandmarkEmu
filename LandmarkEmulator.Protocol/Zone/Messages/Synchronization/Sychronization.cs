// Synchronization 0xC3 (no sub, both ways in one layout): the clock sync (rewrite Phase 5 wave D1, lane L12; a
// legacy-form model on the Synchronization opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Clock sync, NTP style. All fields are 64-bit integers, not doubles (0.589 client).
    /// </summary>
    /// <remarks>
    /// The client measures the round trip from <see cref="ClientSendTime"/> and sets its network clock to
    /// <see cref="ServerTime"/> (milliseconds) plus that. Movement packets are stamped with this clock and other clients
    /// play them back by it, so every client must get the same server clock.
    /// </remarks>
    [ZoneMessage(ZoneBase.Synchronization, Direction.Both)]
    public sealed class Synchronization : ZoneMessage
    {
        public ulong ClientSendTime { get; set; }
        public ulong Time2 { get; set; }
        /// <summary>
        /// Client wall clock (Unix seconds).
        /// </summary>
        public ulong ClientTime { get; set; }
        public ulong ServerTime { get; set; }
        public ulong ServerTime2 { get; set; }
        public ulong Time3 { get; set; }
        /// <summary>
        /// +0x40 the client's answer to a server Synchronization: the 0.695 handler FUN_142ce7090 applies a server one
        /// (FUN_143bf9610) and sends it back with +0x40 = 1, while its own five-second request (FUN_142cd4e60) has 0 [P].
        /// The server answers only requests (false) and sends false.
        /// </summary>
        public bool IsReply { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ClientSendTime = reader.ReadU64();
            Time2 = reader.ReadU64();
            ClientTime = reader.ReadU64();
            ServerTime = reader.ReadU64();
            ServerTime2 = reader.ReadU64();
            Time3 = reader.ReadU64();
            IsReply = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(ClientSendTime);
            writer.WriteU64(Time2);
            writer.WriteU64(ClientTime);
            writer.WriteU64(ServerTime);
            writer.WriteU64(ServerTime2);
            writer.WriteU64(Time3);
            writer.WriteBool(IsReply);
        }
    }
}
