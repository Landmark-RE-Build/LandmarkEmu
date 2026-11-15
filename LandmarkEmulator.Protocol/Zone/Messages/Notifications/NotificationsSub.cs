// The sub-opcodes of the Notifications family 0x01 the client sends (rewrite Phase 4, lane L1b; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of Notifications 0x01 (u32 sub, bytes 01 00): the Game Action Queue's requests. Written by hand,
    /// next to the family's messages: the client's packet-id tables do not name this family's subs (the research trace's
    /// coverage table does: Notifications::ListNotificationsPacket 1, AddNotificationPacket 2, UpdateNotificationPacket 3,
    /// all C→S), so tools/refactor/zone_subs.py generates no <c>Zone/Subs/NotificationsSub.cs</c>.
    /// </summary>
    public static class NotificationsSub
    {
        public const uint ListNotifications = 0x1;
        public const uint AddNotification = 0x2;
        public const uint UpdateNotification = 0x3;
    }
}
