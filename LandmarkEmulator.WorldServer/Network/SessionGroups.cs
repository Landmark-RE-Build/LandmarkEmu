namespace LandmarkEmulator.WorldServer.Network
{
    /// <summary>Sending one packet to several players (the players on a landscape, a prop's viewers, a group).</summary>
    /// <remarks>
    /// Rewrite step P4 gave these their form over players; the forms over sessions (one-line bridges) went in step P6,
    /// once no code handed over a collection of sessions.
    /// </remarks>
    public static class SessionGroups
    {
        /// <summary>Queues the same message for each player, in order.</summary>
        public static void EnqueueToAll(this IEnumerable<Player> sessions, IWritable message)
        {
            foreach (Player session in sessions)
                session.EnqueueMessage(message);
        }

        /// <summary>
        /// Sends one model to each player, in order, serialized once (rewrite step W0.5): every player queues the same
        /// <see cref="ZonePacket"/>, as the raw loops queue one built body today, never one serialization per receiver.
        /// Throws for a model without a [ZoneMessage] (<paramref name="registry"/>: the protocol project's by default).
        /// </summary>
        public static void SendToAll(this IEnumerable<Player> sessions, ZoneMessage message, ZoneMessageRegistry registry = null)
            => sessions.SendToAll(ZonePacket.Of(message, registry));

        /// <summary>Queues one packet, built once, for each player, in order.</summary>
        public static void SendToAll(this IEnumerable<Player> sessions, ZonePacket packet)
        {
            foreach (Player session in sessions)
                session.Send(packet);
        }
    }
}
