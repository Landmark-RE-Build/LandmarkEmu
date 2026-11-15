// ClaimsContestHandler.cs: the Claims 0xF9 sub the Economy lane owns, SubmitContestEntry 0x41 (rewrite Phase 5 wave D1,
// lane L8, docs/packets/recipe.md "Wave D"; before, the Claims family's fallback passed it to Game.Sites.Claims).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ClaimsBase 0xF9 sub 0x41 SubmitContestEntry: a site's entry into a build contest, to the commerce back end
    /// (<see cref="Game.Economy.Contests"/>, or the commerce service). The rest of the family is
    /// <see cref="ClaimsHandler"/>'s (the Sites lane).
    /// </summary>
    public static class ClaimsContestHandler
    {
        /// <summary>
        /// SubmitContestEntry (Lua EnterContest from the Contest window): answered with SubmitContestEntryResults 0x18. A
        /// body shorter than 12 bytes (the site and the contest's length) is not acted on, as the old switch did.
        /// </summary>
        [ZoneMessageHandler]
        public static void SubmitContestEntry(WorldSession session, ClaimsSubmitContestEntry entry)
        {
            if (entry.Truncated)
                return;
            Game.WorldChannel.WorldChannelServices.Commerce.ContestSubmit(session.Player, entry);
        }
    }
}
