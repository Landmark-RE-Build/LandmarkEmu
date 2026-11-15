// ChatHandler.cs: the Chat 0x13 handlers; the family's handler class with its packet models since rewrite Phase 4, lane L1b
// (docs/packets/recipe.md), moved from Network/Handlers/ into the Social folder.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ChatBase 0x13 (u16 sub). Sub 1 is a chat line; <see cref="Game.Social.Chat"/> fills in the real sender and relays it
    /// by channel. Room requests go to the social service seam (<see cref="Game.Social.SocialServices"/>: the world's own
    /// rooms, or handed on to the social service).
    /// </summary>
    [ZoneFamily(ZoneBase.Chat)]
    public static class ChatHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>PacketChat (0x13 sub 1): a chat line.</summary>
        [ZoneMessageHandler]
        public static void Line(WorldSession session, PacketChat line) => Game.Social.Chat.Handle(session.Player, line);

        /// <summary>PlayerPublicChatJoinRoomRequest (0x13 sub 0x0A): /join.</summary>
        [ZoneMessageHandler]
        public static void JoinRoom(WorldSession session, PlayerPublicChatJoinRoomRequest request)
            => Game.Social.SocialServices.Service.ChatJoinRoom(session.Player, request);

        /// <summary>PlayerPublicChatLeaveRoomRequest (0x13 sub 0x0C): /leave.</summary>
        [ZoneMessageHandler]
        public static void LeaveRoom(WorldSession session, PlayerPublicChatLeaveRoomRequest request)
            => Game.Social.SocialServices.Service.ChatLeaveRoom(session.Player, request);

        /// <summary>Every other ChatBase sub: counted and logged (the old switch's default).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            Network.OpcodeStats.Unanswered("Chat 0x13", message.Sub);
            log.Debug($"Unhandled chat request {message.Sub}.");
        }
    }
}
