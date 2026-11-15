// WorldChannelVoteSeamTests.cs: the world-channel seam's vote calls answer as the zone's Ratings does (rewrite Phase 4
// lane L1b: IWorldChannelService.ClaimVote / CanVote take the Rating models; since wave D2 they are the only forms).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="LocalWorldChannelService"/>: <c>ClaimVote(Player, RatingAddVote)</c> and <c>CanVote(Player,
    /// RatingCanVoteRequest)</c> send the player exactly what <c>Ratings.AddVote</c> / <c>Ratings.CanVote</c> send for
    /// the model's values.
    /// </summary>
    public sealed class WorldChannelVoteSeamTests
    {
        private const ulong Guid = 0x7D80_0A71;

        [Fact]
        public void ClaimVote_TheModel_AnswersAsRatings()
        {
            var vote = new RatingAddVote { Category = "Claims", ItemId = "4242" };
            Assert.Equal(Answer(s => Ratings.AddVote(s.Player, vote.Category, vote.ItemId)),
                Answer(s => new LocalWorldChannelService().ClaimVote(s.Player, vote)));
        }

        [Fact]
        public void CanVote_TheModel_AnswersAsRatings()
        {
            var request = new RatingCanVoteRequest { Strings = new List<string> { "Claims", "4242", "", "" } };
            Assert.Equal(Answer(s => Ratings.CanVote(s.Player, request.Strings)),
                Answer(s => new LocalWorldChannelService().CanVote(s.Player, request)));
        }

        /// <summary>
        /// What the player is sent by one call (in a fresh world, so the two calls see the same state). The vote reads the
        /// gallery (Commerce.IsOnGallery), which loads Commerce's market cache from the empty test database and keeps it:
        /// FakeWorld's reset leaves that cache by design, and a later test (the sub sweep's SubmitContestEntry rows in
        /// reverse order) would see it loaded. Commerce's static state is put back afterwards.
        /// </summary>
        private static List<string> Answer(Action<WorldSession> call)
        {
            using var commerce = new DefinitionsStaticState(typeof(LandmarkEmulator.WorldServer.Game.Economy.Commerce));
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Voter");
            FakeWorld.Drain(player);
            call(player);
            List<string> sent = FakeWorld.Drain(player).Select(Convert.ToHexString).ToList();
            Assert.NotEmpty(sent);
            return sent;
        }
    }
}
