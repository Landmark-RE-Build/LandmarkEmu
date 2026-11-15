// ContestEntryGoldenTests.cs: the request and send-site goldens of a contest entry (ClaimsBase 0xF9 sub 0x41
// SubmitContestEntry, answered with sub 0x18 SubmitContestEntryResults), recorded on the code before the sub got its
// model (rewrite Phase 5 wave D1, lane L8, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Claims/L8-*.hex</c>:
    /// <list type="bullet">
    ///   <item><c>L8-World-Request-&lt;case&gt;.hex</c>: what the player is sent for each SubmitContestEntry {u64 site, str
    ///     contest, u32 n × (u32 + bytes) screenshots, u8} fed through the receive path with the in-process commerce back
    ///     end (<see cref="Contests"/>): an empty and a short body (nothing), a site that does not exist, another player's
    ///     site, an own site not in the gallery, an unknown contest, a contest past its entries (with screenshots, with a
    ///     screenshot list that ends early, with trailing bytes), a contest name longer than the body (nothing). Each
    ///     refusal is a SubmitContestEntryResults 0x18 {false, site name, contest name}.</item>
    ///   <item><c>L8-World-RemoteAway.hex</c>: the world's answer while the commerce service is unreachable
    ///     (<see cref="RemoteCommerceService"/>): {false, site name, contest name as sent}; a body without the site and
    ///     the contest is dropped.</item>
    /// </list>
    /// An accepted entry is not recorded: it writes the contests folder (entries.json, the screenshots). The contests
    /// and the gallery listing are set in memory and put back afterwards; the character database is the empty stand-in
    /// (<see cref="PlayerGoldenDatabase"/>).
    /// </summary>
    public sealed class ContestEntryGoldenTests
    {
        private const ulong Guid = 0x7D80_0841;
        private const ulong Listed = 0x8401, NotListed = 0x8402, Others = 0x8403, Missing = 0x8404;

        private static byte[] Packet(byte[] body) => ZoneWire.Of(ZoneMessageOpcode.ClaimsBase, new byte[] { 0x41 }.Concat(body).ToArray());

        /// <summary>A SubmitContestEntry body as the client writes it, with <paramref name="shots"/> screenshots and the u8.</summary>
        private static byte[] Entry(ulong site, string contest, params byte[][] shots) => Wire.Write(w =>
        {
            w.Write(site);
            w.Write(contest);
            w.Write((uint)shots.Length);
            foreach (byte[] shot in shots)
            {
                w.Write((uint)shot.Length);
                w.WriteBytes(shot);
            }
            w.Write((byte)0);
        });

        public static IEnumerable<object[]> Requests => new[]
        {
            "Empty", "Short", "UnknownSite", "OthersSite", "NotListed", "UnknownContest", "Closed", "Screenshots",
            "ScreenshotsEndEarly", "Trailing", "ContestTooLong",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var scene = new Scene();
            byte[] body = name switch
            {
                "Empty" => Array.Empty<byte>(),
                "Short" => BitConverter.GetBytes(Listed),
                "UnknownSite" => Entry(Missing, "Open Contest"),
                "OthersSite" => Entry(Others, "Open Contest"),
                "NotListed" => Entry(NotListed, "Open Contest"),
                "UnknownContest" => Entry(Listed, "No Such Contest"),
                "Closed" => Entry(Listed, "contest_two"),
                "Screenshots" => Entry(Listed, "Voting Contest", new byte[] { 1, 2, 3 }, Array.Empty<byte>()),
                "ScreenshotsEndEarly" => Wire.Write(w => { w.Write(Listed); w.Write("Voting Contest"); w.Write(3u); w.Write(2u); w.Write((ushort)0x0201); w.Write(40u); w.Write(7u); }),
                "Trailing" => Entry(Missing, "Open Contest").Concat(new byte[] { 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 }).ToArray(),
                _ => Wire.Write(w => { w.Write(Listed); w.Write(0xFFFFu); w.Write((byte)'A'); }),
            };
            FakeWorld.FeedUnchecked(scene.Player, Packet(body));
            Golden.MatchPackets($"Packets/Claims/L8-World-Request-{name}", FakeWorld.Drain(scene.Player),
                "ClaimsBase 0xF9 sub 0x41 SubmitContestEntry fed through the receive path with the in-process commerce back end (ContestEntryGoldenTests).");
        }

        [Fact]
        public void World_RemoteAway_MatchesTheGolden()
        {
            using var scene = new Scene();
            var remote = new RemoteCommerceService("127.0.0.1:1", 1);
            // The bodies as the dispatcher reads them; a body without the site and the contest reads truncated and is not
            // handed on (ClaimsContestHandler), so it adds nothing.
            foreach (byte[] body in new[] { Entry(Listed, "Open Contest", new byte[] { 5 }), Entry(Missing, "Elsewhere"), BitConverter.GetBytes(Listed) })
            {
                Assert.True(ZoneMessage.TryRead(body, out ClaimsSubmitContestEntry entry));
                if (!entry.Truncated)
                    remote.ContestSubmit(scene.Player.Player, entry);
            }
            SweepRecorder.SettleBackgroundWork(scene.Player);
            Golden.MatchPackets("Packets/Claims/L8-World-RemoteAway", FakeWorld.Drain(scene.Player),
                "SubmitContestEntry while the commerce service is unreachable: the world's own refusal (ContestEntryGoldenTests).");
        }

        /// <summary>
        /// One player in a fresh world with three sites (one listed in the gallery, one not, one of another player) and two
        /// contests (one taking entries, one voting). The contests, the claims and the market cache are not part of the
        /// test reset: <see cref="DefinitionsStaticState"/> puts their start state back at the end.
        /// </summary>
        private sealed class Scene : IDisposable
        {
            private const BindingFlags Statics = BindingFlags.NonPublic | BindingFlags.Static;
            private readonly DefinitionsStaticState state = new(typeof(Commerce), typeof(Contests), typeof(Claims));
            private readonly FakeWorld world = new(deterministic: true);
            private readonly IDisposable database = PlayerGoldenDatabase.Use();

            public WorldSession Player { get; }

            public Scene()
            {
                Player = world.Session(Guid, "Entrant");
                FakeWorld.Drain(Player);
                long now = GameClock.UtcNowOffset.ToUnixTimeSeconds();
                typeof(Contests).GetField("contests", Statics)!.SetValue(null, new List<Contests.Contest>
                {
                    new() { Id = 1, Key = "contest_one", Name = "Open Contest", State = 1, SubmissionsStart = now - 10, VotingStart = now + 1000, JudgingStart = now + 2000 },
                    new() { Id = 2, Key = "contest_two", Name = "Voting Contest", State = 1, SubmissionsStart = now - 100, VotingStart = now - 10, JudgingStart = now + 2000 },
                });
                typeof(Contests).GetField("entries", Statics)!.SetValue(null, new List<Contests.Entry>());
                typeof(Commerce).GetField("marketDesigns", Statics)!.SetValue(null, new HashSet<ulong>());
                typeof(Commerce).GetField("galleryClaims", Statics)!.SetValue(null, new HashSet<ulong> { Listed, Others });
                lock (Private.Field(typeof(Claims), "sync"))
                {
                    var claims = (List<ClaimModel>)Private.Field(typeof(Claims), "claims");
                    claims.Add(new ClaimModel { Id = Listed, OwnerGuid = Guid, Name = "Listed Site" });
                    claims.Add(new ClaimModel { Id = NotListed, OwnerGuid = Guid, Name = "Unlisted Site" });
                    claims.Add(new ClaimModel { Id = Others, OwnerGuid = Guid + 1, Name = "Neighbour's Site" });
                }
            }

            public void Dispose()
            {
                database.Dispose();
                world.Dispose();
                state.Dispose();
            }
        }
    }
}
