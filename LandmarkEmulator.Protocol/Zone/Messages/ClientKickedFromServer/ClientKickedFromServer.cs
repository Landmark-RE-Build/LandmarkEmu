// ClientKickedFromServer 0x53 (S→C, no sub): the kick's message box (rewrite Phase 4 lane L12; written by hand in
// Game/Operations/Kicks before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientKickedFromServer, family 0x53 without a sub, S→C [P class]. Layout <c>{str message}</c>: the client shows
    /// the message and the server closes the connection 1.5 s later (Game/Operations/Kicks.KickNow, which cuts the message
    /// to 127 UTF-8 bytes, Kicks.MaxMessageBytes).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientKickedFromServer, Direction.ToClient)]
    public sealed class ClientKickedFromServer : ZoneMessage
    {
        public string Message { get; set; } = "";

        public override void Read(GamePacketReader reader) => Message = reader.ReadStr();

        public override void Write(GamePacketWriter writer) => writer.WriteStr(Message);
    }
}
