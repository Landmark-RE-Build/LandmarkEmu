// Notifications 0x01 sub 1 (C→S): Notifications::ListNotificationsPacket (rewrite Phase 4, lane L1b; the legacy
// NotificationRequest read the family before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Notifications::ListNotificationsPacket, Notifications 0x01 sub 1, C→S (the 0.589 and 0.695 clients' functions) [P class and number]. Its layout is
    /// not traced (OPEN-LEADS): the server never read it, so the whole body is the <see cref="Tail"/> and every body reads.
    /// Logged only (WorldServer Network/Handlers/Social/NotificationsHandler).
    /// </summary>
    [ZoneMessage(ZoneBase.Notifications, NotificationsSub.ListNotifications, Direction.ToServer)]
    public sealed class ListNotifications : ZoneMessage
    {
        /// <summary>The body, unread.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
