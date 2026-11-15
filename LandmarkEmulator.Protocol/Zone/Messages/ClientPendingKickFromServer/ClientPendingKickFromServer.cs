// ClientPendingKickFromServer 0x65 (S→C, no sub): the kick countdown warning (rewrite Phase 4 lane L12; written by hand in
// Game/Operations/Kicks before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientPendingKickFromServer, family 0x65 without a sub, S→C [P class]. Layout <c>{str message, u32 seconds}</c>:
    /// the client's warning that it will be removed in that many seconds. Sent by Game/Operations/Kicks (a timed kick's
    /// warnings, when PendingKickPacket is on; the message cut to 127 UTF-8 bytes) and by Shutdown's last warning step.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientPendingKickFromServer, Direction.ToClient)]
    public sealed class ClientPendingKickFromServer : ZoneMessage
    {
        public string Message { get; set; } = "";
        public uint Seconds { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Message = reader.ReadStr();
            Seconds = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Message);
            writer.WriteU32(Seconds);
        }
    }
}
