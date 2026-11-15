namespace LandmarkEmulator.SocialServer
{
    /// <summary>
    /// The client packets the social service sends (through the world / gateway, TunnelPacketToExternalConnection),
    /// whole: the zone opcode's wire bytes, then the body, in the 0.695 client's numbering, sent as given (docs/protocol.md §1.6). Layouts are the ones the world server
    /// sent before the split (Game/Social/Friends.cs), traced in the client. A family that has its packet models
    /// (LandmarkEmulator.Protocol: ShowSystemMessage 0x69 and Ignore 0x72 since rewrite step W0.7, Friend 0x4D and the
    /// friend request popup Command 0x1E sub 0x13 since Phase 4, lane L1a) is sent as the model, so the layout is written
    /// once for both processes (<see cref="SocialHub.SendTo(OnlineCharacter, ZoneMessage)"/>); this class keeps the codes
    /// and texts those packets carry. (The mail family's builder, its MailBase opcode, the Build helper and WriteName
    /// went in Phase 4 core step 3: MailService sends the family's models since lane L1b, so nothing called them.)
    /// </summary>
    public static partial class ClientPackets
    {
        /// <summary>FriendMessage code 0x0C: "Friend request failed.  Player [player] does not exist." (UI.FriendRequestInvalidName).</summary>
        public const byte FriendMessageInvalidName = 0x0C;
        /// <summary>FriendMessage codes of a request (0.695 FUN_143542b80): 1 accepted (9500), 2 declined (9501), 3 timed out
        /// (9502), 5 "Friend request sent to [*player*]." (9503), 8 NoFriendSpam.</summary>
        public const byte FriendMessageAccepted = 1, FriendMessageDeclined = 2, FriendMessageTimedOut = 3, FriendMessageRequested = 5,
            FriendMessageNoSpam = 8;

        /// <summary>Client texts: 558682 "[*message*]" (plain line), 560744 FriendYourself, 560710 FriendAlreadyOnList,
        /// 560713 FriendRemoved ("[*player*] has been removed from your friends list.").</summary>
        public const uint PlainMessageText = 558682, FriendYourselfText = 560744, FriendAlreadyOnListText = 560710,
            FriendRemovedText = 560713;

        /// <summary>The client's own system line for text <paramref name="textId"/> with [*name*] parameters (ShowSystemMessage 0x69).</summary>
        public static ShowSystemMessage SystemMessage(uint textId, params (string Name, string Value)[] parameters)
            => ShowSystemMessage.Of(textId, "", parameters);

        /// <summary>A plain system line (text 558682 "[*message*]"), as the world's Chat.System.</summary>
        public static ShowSystemMessage SystemLine(string message) => SystemMessage(PlainMessageText, ("message", message));
    }
}
