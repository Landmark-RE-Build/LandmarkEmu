// Notifications 0x01 sub 3 (C→S): a Game Action Queue entry changed state (rewrite Phase 4, lane L1b; the legacy
// NotificationRequest read the family before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Notifications::UpdateNotificationPacket, Notifications 0x01 sub 3, C→S (0.695 FUN_14332f4b0 / FUN_143338890; and both
    /// clients' table readers) [P]. Layout: <c>{u64 notification id, u32 state}</c>. State 4
    /// means the Game Action Queue entry is finished: it is sent after Accept, after Decline (GameActionQueue.Respond →
    /// FUN_143338690, entry slot 7 FUN_14332f940) and on Remove, so it is no answer by itself; each popup answers through
    /// its own packet (group invite: GroupsBase Join, guild invite: GuildBase InviteReply). Logged only
    /// (WorldServer Network/Handlers/Social/NotificationsHandler).
    /// <para>Lenient: the server never read the fields, so any body reads. A body shorter than the two fields sets
    /// <see cref="ZoneMessage.Truncated"/> (the fields it held are read); bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Notifications, NotificationsSub.UpdateNotification, Direction.ToServer)]
    public sealed class UpdateNotification : ZoneMessage
    {
        /// <summary>The Game Action Queue entry.</summary>
        public ulong NotificationId { get; set; }

        /// <summary>Its new state (4 = finished).</summary>
        public uint State { get; set; }

        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the 2 fields a short body held, kept for <see cref="Write"/> when Truncated.</summary>
        private int fieldsRead = 2;

        public override void Read(GamePacketReader reader)
        {
            ulong id = 0;
            uint state = 0;
            // A chain: a failed TryRead consumes nothing, so it stops there.
            fieldsRead = !reader.TryReadU64(out id) ? 0 : !reader.TryReadU32(out state) ? 1 : 2;
            Truncated = fieldsRead < 2;
            NotificationId = id;
            State = state;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got, then the Tail (docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 2;
            if (fields > 0)
                writer.WriteU64(NotificationId);
            if (fields > 1)
                writer.WriteU32(State);
            writer.WriteBytes(Tail);
        }
    }
}
