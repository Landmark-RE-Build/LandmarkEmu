// NotificationsHandler.cs: the Notifications 0x01 handlers; split out of InteractionHandler in rewrite step H3a
// (docs/refactor-plan.md "Handlers"), the family's handler class with its packet models since rewrite Phase 4, lane L1b
// (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Notifications 0x01 (u32 sub, bytes 01 00): the Game Action Queue. Nothing is answered: every request, bound by its
    /// model or not, is logged with its body (the line the old handler wrote). UpdateNotification (sub 3) state 4 means an
    /// entry is finished; it is sent after Accept, Decline and Remove alike, so it is no answer by itself: each popup
    /// answers through its own packet (group invite: GroupsBase Join, guild invite: GuildBase InviteReply).
    /// </summary>
    [ZoneFamily(ZoneBase.Notifications)]
    public static class NotificationsHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>ListNotifications (0x01 sub 1).</summary>
        [ZoneMessageHandler]
        public static void List(WorldSession session, ListNotifications request) => Logged(session, NotificationsSub.ListNotifications, request.Source);

        /// <summary>AddNotification (0x01 sub 2).</summary>
        [ZoneMessageHandler]
        public static void Add(WorldSession session, AddNotification request) => Logged(session, NotificationsSub.AddNotification, request.Source);

        /// <summary>UpdateNotification (0x01 sub 3): a Game Action Queue entry changed state.</summary>
        [ZoneMessageHandler]
        public static void Update(WorldSession session, UpdateNotification request) => Logged(session, NotificationsSub.UpdateNotification, request.Source);

        /// <summary>Every other Notifications sub: logged the same way.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message) => Logged(session, message.Sub, message.Body);

        /// <summary>The old handler's debug line: the sub and the body as the client sent it.</summary>
        private static void Logged(WorldSession session, uint sub, ReadOnlyMemory<byte> body)
            => log.Debug($"Notification 0x{sub:X} from {session.Player.CharacterName}: {BitConverter.ToString(body.ToArray())}");
    }
}
