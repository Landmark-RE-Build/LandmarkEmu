// RatingGoldenTests.cs: the request and send-site goldens of the Rating family (RatingBase 0xA7, u8 sub, both
// directions), recorded on the code before the family got its models (rewrite Phase 4 lane L8, commit A of the
// per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Rating/World-Request-&lt;case&gt;.hex</c>: what the player is sent for each Rating request fed
    /// through the receive path, the world-channel and commerce back ends in process:
    /// <list type="bullet">
    ///   <item>RequestContestsRequest (sub 0x1D) → RequestContestsReply 0x1E {u64 player, u32 n × contest} (two contests,
    ///     one taking entries, one voting; <see cref="Contests.SendList"/>);</item>
    ///   <item>AddVote (sub 8 {str category, str item, str, str, f32, u64}): "Claims" for a site that does not exist
    ///     (VoteReply 0x12 not counted and the chat line), "Contests" for an own entry (VoteReply from the commerce back
    ///     end, not counted), another category, an item id that is not a number, a short body;</item>
    ///   <item>CanVoteRequest (sub 0x18 {four strings, u64}) → CanVoteReply 0x19: a site id among the strings, none, a
    ///     body that ends early;</item>
    ///   <item>an unhandled sub and an empty body (no sub byte).</item>
    /// </list>
    /// The contests are set in memory (no Contests folder is read or written) and, with the caches the votes load, put
    /// back afterwards; the character
    /// database is the empty stand-in (<see cref="PlayerGoldenDatabase"/>).
    /// </summary>
    public sealed class RatingGoldenTests
    {
        private const ulong Guid = 0x7D80_0301;
        private const ulong Site = 4242;

        private static byte[] Packet(params byte[] subAndBody) => ZoneWire.Of(ZoneMessageOpcode.RatingBase, subAndBody);

        private static byte[] Strings(byte sub, Action<GamePacketWriter> write) => new[] { sub }.Concat(Wire.Write(write)).ToArray();

        private static byte[] AddVote(string category, string item)
            => Strings(8, w => { w.Write(category); w.Write(item); w.Write(""); w.Write(""); w.Write(1f); w.Write(0ul); });

        public static IEnumerable<object[]> Requests => new[]
        {
            "Contests", "VoteClaimUnknown", "VoteContestOwn", "VoteOtherCategory", "VoteNotNumber", "VoteShort",
            "CanVote", "CanVoteNoSite", "CanVoteShort", "Unknown", "Empty",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            // The market / gallery cache (Commerce), the contests and the claims a vote reads are loaded on first use and
            // are not part of the test reset: their start state is put back afterwards.
            using var state = new DefinitionsStaticState(typeof(Commerce), typeof(Contests), typeof(Claims));
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Voter");
            FieldInfo contestsField = typeof(Contests).GetField("contests", BindingFlags.NonPublic | BindingFlags.Static)!;
            FieldInfo entriesField = typeof(Contests).GetField("entries", BindingFlags.NonPublic | BindingFlags.Static)!;
            object contestsBefore = contestsField.GetValue(null), entriesBefore = entriesField.GetValue(null);
            long now = GameClock.UtcNowOffset.ToUnixTimeSeconds();
            contestsField.SetValue(null, new List<Contests.Contest>
            {
                new() { Id = 1, Key = "contest_one", Name = "Open Contest", State = 1, SubmissionsStart = now - 10, VotingStart = now + 1000, JudgingStart = now + 2000 },
                new() { Id = 2, Key = "contest_two", Name = "Voting Contest", State = 1, SubmissionsStart = now - 100, VotingStart = now - 10, JudgingStart = now + 2000 },
            });
            entriesField.SetValue(null, new List<Contests.Entry>
            {
                new() { ContestId = 2, ClaimId = Site, OwnerGuid = Guid, Owner = "Voter", Site = "Mine", Voters = new List<ulong> { 7, 8 } },
            });
            try
            {
                void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(player, wire);
                switch (name)
                {
                    case "Contests": FakeWorld.Feed(player, Packet(0x1D)); break;
                    case "VoteClaimUnknown": FakeWorld.Feed(player, Packet(AddVote("Claims", Site.ToString()))); break;
                    case "VoteContestOwn": FakeWorld.Feed(player, Packet(AddVote("Contests", Site.ToString()))); break;
                    case "VoteOtherCategory": FakeWorld.Feed(player, Packet(AddVote("Other", Site.ToString()))); break;
                    case "VoteNotNumber": FakeWorld.Feed(player, Packet(AddVote("Claims", "site"))); break;
                    case "VoteShort": Unchecked(Packet(Strings(8, w => w.Write("Claims")))); break;
                    case "CanVote":
                        FakeWorld.Feed(player, Packet(Strings(0x18, w => { w.Write("Claims"); w.Write("x"); w.Write(Site.ToString()); w.Write(""); w.Write(0ul); })));
                        break;
                    case "CanVoteNoSite":
                        FakeWorld.Feed(player, Packet(Strings(0x18, w => { w.Write("a"); w.Write("b"); w.Write("c"); w.Write("d"); w.Write(0ul); })));
                        break;
                    case "CanVoteShort": Unchecked(Packet(Strings(0x18, w => { w.Write(Site.ToString()); w.Write((byte)3); }))); break;
                    case "Unknown": Unchecked(Packet(0x05, 1, 2, 3)); break;
                    case "Empty": Unchecked(Packet()); break;
                }
                Golden.MatchPackets($"Packets/Rating/World-Request-{name}", FakeWorld.Drain(player),
                    "RatingBase 0xA7 fed through the receive path: contest list, votes, can-vote, unhandled and empty (RatingGoldenTests).");
            }
            finally
            {
                contestsField.SetValue(null, contestsBefore);
                entriesField.SetValue(null, entriesBefore);
            }
        }
    }
}
