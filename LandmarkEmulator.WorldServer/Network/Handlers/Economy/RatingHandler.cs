// RatingHandler.cs: the Rating 0xA7 handlers (rewrite Phase 4 lane L8, the per-family recipe in docs/packets/recipe.md;
// split out of MiscHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// RatingBase 0xA7 (u8 sub): contests and claim votes. The family class: the client's other subs go to
    /// <see cref="Other"/>, which logs them as the old handler did (nothing is answered).
    /// </summary>
    [ZoneFamily(ZoneBase.Rating)]
    public static class RatingHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// RequestContestsRequest (sub 0x1D; Lua RequestContests, sent often): answered with RequestContestsReply 0x1E by
        /// the commerce back end (<see cref="Game.Economy.Contests"/>, or the commerce service).
        /// </summary>
        [ZoneMessageHandler]
        public static void RequestContests(WorldSession session, RatingRequestContestsRequest request)
            => Game.WorldChannel.WorldChannelServices.Commerce.ContestList(session.Player);

        /// <summary>
        /// AddVote (sub 8): <see cref="Game.Economy.Ratings"/> through the world-channel back end (its claim votes; the
        /// contest votes go on to commerce). A body too short for the category and the item id is dropped by the
        /// dispatcher, as the old reader threw.
        /// </summary>
        [ZoneMessageHandler]
        public static void AddVote(WorldSession session, RatingAddVote vote)
            => Game.WorldChannel.WorldChannelServices.WorldChannel.ClaimVote(session.Player, vote);

        /// <summary>CanVoteRequest (sub 0x18): <see cref="Game.Economy.Ratings"/> through the world-channel back end.</summary>
        [ZoneMessageHandler]
        public static void CanVote(WorldSession session, RatingCanVoteRequest request)
            => Game.WorldChannel.WorldChannelServices.WorldChannel.CanVote(session.Player, request);

        /// <summary>Every other sub: the info line the old handler wrote (the body with its sub).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            // The body after the opcode as the old handler logged it: {u8 sub, the client's bytes}.
            var bytes = new byte[message.Body.Length + 1];
            bytes[0] = (byte)message.WireSub;
            message.Body.Span.CopyTo(bytes.AsSpan(1));
            log.Info($"Rating request from {session.Player.CharacterName}: {BitConverter.ToString(bytes)}");
        }
    }
}
