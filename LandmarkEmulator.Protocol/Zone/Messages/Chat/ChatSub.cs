// The sub-opcodes of the Chat family 0x13 (rewrite Phase 4, lane L1b; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of ChatBase 0x13 (u16 sub), 0.589 and 0.695 alike. Written by hand, next to the family's messages:
    /// the client's packet-id tables do not name this family's subs (the research trace's coverage table does, with the
    /// client classes), so tools/refactor/zone_subs.py generates no <c>Zone/Subs/ChatSub.cs</c>. Room requests and routed
    /// lines come on the World channel.
    /// </summary>
    public static class ChatSub
    {
        /// <summary>PacketChat, both directions.</summary>
        public const uint Chat = 0x1;
        public const uint EnterArea = 0x2;
        public const uint DebugChat = 0x3;
        public const uint FromStringId = 0x4;
        public const uint TellEcho = 0x5;
        public const uint CreateRoomResponse = 0x7;
        public const uint RoomInviteNotification = 0x8;
        public const uint RoomInfoNotification = 0x9;
        public const uint JoinRoomRequest = 0xA;
        public const uint JoinRoomResponse = 0xB;
        public const uint LeaveRoomRequest = 0xC;
        public const uint LeaveRoomResponse = 0xD;
        public const uint DestroyRoomResponse = 0xF;
        public const uint TransferOwnershipResponse = 0x11;
        public const uint InviteUserResponse = 0x13;
        public const uint SendChatHistory = 0x14;
    }
}
