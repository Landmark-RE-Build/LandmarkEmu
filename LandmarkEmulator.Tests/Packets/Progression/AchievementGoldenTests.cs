// AchievementGoldenTests.cs: the send-site and request goldens of the Achievement family (AchievementBase 0x92, u8 sub,
// both directions), recorded on the code before the family got its models (rewrite Phase 4 lane L4, commit A of the
// per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Achievement family with the shipped goal definitions loaded as the start-up loads them
    /// (<see cref="Achievements.Load"/>; the goal tables are put back afterwards), an empty character database
    /// (<see cref="PlayerGoldenDatabase"/>) and the deterministic clock:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Achievement/World-Initial.txt</c>: <see cref="Achievements.SendInitial"/> of a fresh
    ///     character and of one with progress (the per-character Initialize list, sub 3, then TrackerInitialize, sub
    ///     0x0B). The list is about 380 KB, so each packet is pinned by its length and SHA-256 (and its bytes when it is
    ///     short).</item>
    ///   <item><c>World-Progress.hex</c>: counting towards objectives: the Getting Started goal 471 step by step
    ///     (ObjectiveComplete, sub 8; AchievementComplete, sub 4; the reward items; the next goal's ObjectiveActivated,
    ///     sub 6; TrackerInitialize) and a counted objective (ObjectiveActivated, then ObjectiveUpdate, sub 7).</item>
    ///   <item><c>World-Add.hex</c>: <see cref="Achievements.SendAdd"/> of a goal tier (sub 2, one patched record).</item>
    ///   <item><c>World-Announce-A.hex</c> / <c>-B.hex</c>: the GlobalAnnounce (sub 0x0F) to everyone online.</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: TrackerUpdate (sub 0x0C {u32 n records, u32 n, n × u32 id, u32
    ///     removed}) fed through the receive path, each followed by the tracker the server would send back
    ///     (TrackerInitialize), for: track, untrack, an unknown goal, Props To You (which counts for its own goal), too
    ///     many ids, a count longer than the body, a short and an empty body, trailing bytes, another sub.</item>
    /// </list>
    /// </summary>
    public sealed class AchievementGoldenTests
    {
        private const ulong Me = 0x7D63_0001, Other = 0x7D63_0002;

        /// <summary>Runs <paramref name="use"/> with the shipped goals loaded, then puts the goal tables back.</summary>
        private static void WithAchievements(Action<FakeWorld> use)
        {
            using var state = new DefinitionsStaticState(typeof(Achievements));
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            Achievements.Load(Defs.Achievements);
            use(world);
        }

        /// <summary>Packets as text: per packet its length and SHA-256, and its bytes when it is at most 256 long.</summary>
        private static string Summary(IReadOnlyList<byte[]> packets)
        {
            var text = new StringBuilder();
            text.Append("packets: ").Append(packets.Count).Append('\n');
            foreach (byte[] p in packets)
            {
                text.Append(p.Length).Append(" bytes, sha256 ").Append(Convert.ToHexString(SHA256.HashData(p))).Append('\n');
                if (p.Length <= 256)
                    text.Append("  ").Append(Convert.ToHexString(p)).Append('\n');
            }
            return text.ToString();
        }

        private static byte[] TrackerUpdate(byte sub, params byte[][] parts)
            => ZoneWire.Of(ZoneMessageOpcode.AchievementBase, new[] { sub }.Concat(parts.SelectMany(p => p)).ToArray());

        private static byte[] U32(uint value) => BitConverter.GetBytes(value);

        private static byte[] Ids(params uint[] ids) => U32((uint)ids.Length).Concat(ids.SelectMany(U32)).ToArray();

        /// <summary>The first goal (by id) that is not a daily, not a Getting Started goal, not a tier, and has an
        /// objective that starts inactive and counts to more than 1.</summary>
        private static (Achievements.Achievement Goal, Achievements.Objective Objective) CountedObjective()
            => Achievements.AchievementsForTests.Values.OrderBy(a => a.Id)
                .Where(a => !a.Daily && a.UnlockedBy == 0 && Array.IndexOf(Achievements.GettingStarted, a.Id) < 0)
                .SelectMany(a => a.Objectives.Where(o => o.CapturedState == 0 && o.Required > 1).Select(o => (a, o)))
                .First();

        [Fact]
        public void World_Initial_MatchesTheGolden() => WithAchievements(world =>
        {
            WorldSession fresh = world.Session(Me, "Starter");
            Achievements.SendInitial(fresh.Player);
            string text = "fresh character\n" + Summary(FakeWorld.Drain(fresh));
            WorldSession busy = world.Session(Other, "Busy");
            (_, Achievements.Objective counted) = CountedObjective();
            Achievements.Progress(busy.Player, counted.Id, 1);
            Achievements.Progress(busy.Player, 728);
            FakeWorld.Drain(busy);
            Achievements.SendInitial(busy.Player);
            text += "with progress\n" + Summary(FakeWorld.Drain(busy));
            Golden.MatchText("Packets/Achievement/World-Initial", text,
                "AchievementBase 0x92 Initialize (sub 3) and TrackerInitialize (sub 0x0B) at zone-in, as length + SHA-256 (AchievementGoldenTests).");
        });

        [Fact]
        public void World_Progress_MatchesTheGolden() => WithAchievements(world =>
        {
            WorldSession player = world.Session(Me, "Starter");
            foreach (uint objective in new uint[] { 728, 730, 735, 736, 737, 840, 841, 1322 })
                Achievements.Progress(player.Player, objective);
            (_, Achievements.Objective counted) = CountedObjective();
            Achievements.Progress(player.Player, counted.Id, 1);
            Achievements.Progress(player.Player, counted.Id, 1);
            Golden.MatchPackets("Packets/Achievement/World-Progress", FakeWorld.Drain(player),
                "AchievementBase 0x92 from counting towards objectives: goal 471 to completion, then a counted objective (AchievementGoldenTests).");
        });

        [Fact]
        public void World_Add_MatchesTheGolden() => WithAchievements(world =>
        {
            WorldSession player = world.Session(Me, "Starter");
            Achievements.Achievement tier = Achievements.AchievementsForTests.Values.OrderBy(a => a.Id).First(a => a.UnlockedBy != 0);
            Achievements.SendAdd(player.Player, tier);
            Golden.MatchPackets("Packets/Achievement/World-Add", FakeWorld.Drain(player),
                "AchievementBase 0x92 sub 2 AchievementAdd of the first goal tier (AchievementGoldenTests).");
        });

        [Fact]
        public void World_Announce_MatchesTheGolden() => WithAchievements(world =>
        {
            WorldSession player = world.Session(Me, "Champion");
            WorldSession other = world.Session(Other, "Onlooker");
            PlayerManager.PlayersForTests.Add(player.Player);
            PlayerManager.PlayersForTests.Add(other.Player);
            Private.Call(typeof(Achievements), "Announce", player, Achievements.Get(471), 577_000u);
            Golden.MatchPackets("Packets/Achievement/World-Announce-A", FakeWorld.Drain(player),
                "AchievementBase 0x92 sub 0x0F GlobalAnnounce, to the player (AchievementGoldenTests).");
            Golden.MatchPackets("Packets/Achievement/World-Announce-B", FakeWorld.Drain(other),
                "AchievementBase 0x92 sub 0x0F GlobalAnnounce, to another player online (AchievementGoldenTests).");
        });

        public static IEnumerable<object[]> Requests => new[]
        {
            "Track", "Untrack", "Unknown", "PropsToYou", "TooMany", "CountTooLong", "Short", "Empty", "Trailing", "OtherSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name) => WithAchievements(world =>
        {
            WorldSession player = world.Session(Me, "Watcher");
            const byte Tracker = 0x0C;
            switch (name)
            {
                case "Track": FakeWorld.Feed(player, TrackerUpdate(Tracker, U32(0), Ids(477, 478), U32(0))); break;
                case "Untrack":
                    FakeWorld.Feed(player, TrackerUpdate(Tracker, U32(0), Ids(477, 478), U32(0)));
                    FakeWorld.Feed(player, TrackerUpdate(Tracker, U32(0), Ids(477), U32(1)));
                    break;
                case "Unknown": FakeWorld.Feed(player, TrackerUpdate(Tracker, U32(0), Ids(990_999), U32(0))); break;
                case "PropsToYou": FakeWorld.Feed(player, TrackerUpdate(Tracker, U32(0), Ids(480), U32(0))); break;
                case "TooMany": FakeWorld.FeedUnchecked(player, TrackerUpdate(Tracker, U32(0), Ids(Enumerable.Range(1, 65).Select(i => (uint)i).ToArray()), U32(0))); break;
                case "CountTooLong": FakeWorld.FeedUnchecked(player, TrackerUpdate(Tracker, U32(0), U32(3), U32(477), U32(0))); break;
                case "Short": FakeWorld.FeedUnchecked(player, TrackerUpdate(Tracker, U32(0), U32(1), U32(477)[..3])); break;
                case "Empty": FakeWorld.FeedUnchecked(player, TrackerUpdate(Tracker)); break;
                case "Trailing": FakeWorld.FeedUnchecked(player, TrackerUpdate(Tracker, U32(0), Ids(477), U32(0), new byte[] { 5, 6, 7 })); break;
                case "OtherSub": FakeWorld.FeedUnchecked(player, TrackerUpdate(0x03, U32(0), Ids(477), U32(0))); break;
                default: throw new ArgumentException(name);
            }
            Private.Call(typeof(Achievements), "SendTracker", player);
            Golden.MatchPackets($"Packets/Achievement/World-Request-{name}", FakeWorld.Drain(player),
                $"What the player is sent for AchievementBase 0x92 from the client, case {name}, then the tracker it would get back (AchievementGoldenTests).");
        });
    }
}
