// ChatBase 0x13 sub 0xA (C→S): PlayerPublicChatJoinRoomRequest (rewrite Phase 4, lane L1b; Game/Social/ChatRooms.cs,
// RemoteSocialService.cs and SocialServer/ChatService.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerPublicChatJoinRoomRequestPacket, 0x13 sub 0xA, C→S [P class; 0.589 writer FUN_1432ba400 and one more 0.589 function, and the 0.695
    /// client's function]: /join room [password]. Layout: <c>{str room, str password}</c>; typed through the command runner the
    /// password can arrive inside the room string ("room password", which the server splits). Answered with
    /// <see cref="PlayerPublicChatJoinRoomResponse"/>. Handled by WorldServer Network/Handlers/Social/ChatHandler
    /// (Game/Social/ChatRooms.cs; with a remote social service handed on whole to SocialServer/ChatService.cs, which reads
    /// the same model).
    /// Lenient where the server always was: with fewer than four bytes after the room name there is no password field
    /// (<see cref="ZoneMessage.Truncated"/> set, <see cref="Password"/> empty, those bytes in <see cref="Tail"/>); bytes
    /// after the password were never read and are the <see cref="Tail"/>. The room name is read strictly.
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.JoinRoomRequest, Direction.ToServer)]
    public sealed class PlayerPublicChatJoinRoomRequest : ZoneMessage
    {
        public string Room { get; set; } = "";

        /// <summary>The password; empty when the body ended (fewer than four bytes) after the room name.</summary>
        public string Password { get; set; } = "";

        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Room = reader.ReadStr();
            Truncated = reader.BytesRemaining < 4;
            Password = Truncated ? "" : reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Room);
            // Truncated: Read found no password field (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
                writer.WriteStr(Password);
            writer.WriteBytes(Tail);
        }
    }
}
