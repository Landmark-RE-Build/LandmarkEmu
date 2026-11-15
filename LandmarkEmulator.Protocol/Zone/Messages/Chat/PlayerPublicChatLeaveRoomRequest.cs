// ChatBase 0x13 sub 0xC (C→S): PlayerPublicChatLeaveRoomRequest (rewrite Phase 4, lane L1b; Game/Social/ChatRooms.cs and
// SocialServer/ChatService.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerPublicChatLeaveRoomRequestPacket, 0x13 sub 0xC, C→S [P class; the 0.589 and 0.695 clients' functions]: /leave
    /// room. Layout: <c>{str room, bool}</c>; the server reads only the room name, so the bool (meaning open) and anything
    /// after it are the <see cref="Tail"/>. Answered with <see cref="PlayerPublicChatLeaveRoomResponse"/>. Handled by
    /// WorldServer Network/Handlers/Social/ChatHandler (Game/Social/ChatRooms.cs; with a remote social service handed on
    /// whole to SocialServer/ChatService.cs, which reads the same model). Strict on the room name, as the server always read
    /// it.
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.LeaveRoomRequest, Direction.ToServer)]
    public sealed class PlayerPublicChatLeaveRoomRequest : ZoneMessage
    {
        public string Room { get; set; } = "";

        /// <summary>The client's bool after the name (never read; meaning open), and anything after it.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Room = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Room);
            writer.WriteBytes(Tail);
        }
    }
}
