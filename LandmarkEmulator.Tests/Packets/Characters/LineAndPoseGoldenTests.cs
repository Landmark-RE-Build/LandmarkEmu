// LineAndPoseGoldenTests.cs: send-site goldens of the emote chat lines (ChatFromStringId, Chat 0x13 sub 4) and of a
// story creature's kept pose (AbilityPlayAnim, Ability 0x27 sub 0x12) that lane L10's files write by hand, recorded on
// the code before those sites moved onto the models (rewrite Phase 5 wave D, lane L10, commit A of the per-family
// recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Emote lines: each <c>Golden/Packets/PlayerUpdate/L10-World-Line-&lt;case&gt;.hex</c> holds what the subject is sent
    /// and <c>-Observer.hex</c> what another player on the landscape is sent (an emote word's lines without and with a
    /// target, a word without lines, a non-player speaker's line). Creature pose:
    /// <c>Golden/Packets/Ability/L10-World-Pose-&lt;case&gt;.hex</c> (and <c>-Observer.hex</c>), a story creature's mood and
    /// stance to a player who newly sees it, the creature's guid replaced by <see cref="CreatureGuid"/>.
    /// </summary>
    public sealed class LineAndPoseGoldenTests
    {
        private const ulong SubjectGuid = 0x7D80_0C01, ObserverGuid = 0x7D80_0C02;
        private const ulong CreatureGuid = 0x7D80_0BCC;
        private const uint Zone = 9872;

        public static IEnumerable<object[]> Lines => new[] { "PlayDead", "Bow", "BowTarget", "ShooTarget", "NoLines", "Speaker" }
            .Select(c => new object[] { c });

        public static IEnumerable<object[]> Poses => new[] { "MoodAndStance", "MoodOnly", "Defaults" }.Select(c => new object[] { c });

        private static WorldSession At(FakeWorld world, ulong guid, string name, float x)
        {
            WorldSession s = world.Session(guid, name);
            var character = s.CharacterForTests;
            character.ZoneId = Zone;
            (character.PositionX, character.PositionY, character.PositionZ) = (x, 1010f, 100f);
            return s;
        }

        [Theory]
        [MemberData(nameof(Lines))]
        public void World_Line_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession subject = At(world, SubjectGuid, "Subject", 100f);
            WorldSession observer = At(world, ObserverGuid, "Observer", 104f);
            var zone = new[] { subject.Player, observer.Player };
            switch (name)
            {
                case "PlayDead":
                    Emotes.ShowLines(subject.Player, Emotes.PlayDeadWord, zone);
                    break;
                case "Bow":
                    Emotes.ShowLines(subject.Player, "bow", zone);
                    break;
                case "BowTarget":
                    subject.Player.CurrentTarget = ObserverGuid;
                    Emotes.ShowLines(subject.Player, "bow", zone);
                    break;
                case "ShooTarget":
                    // A word with no targeted line for the player: the plain one, the target still in both.
                    subject.Player.CurrentTarget = ObserverGuid;
                    Emotes.ShowLines(subject.Player, "shoo", zone);
                    break;
                case "NoLines":
                    Emotes.ShowLines(subject.Player, "no-such-word", zone);
                    break;
                case "Speaker":
                    // A story creature's spawner as the speaker (StoryTools "Announce Emotes in Chat"): one packet for all.
                    Emotes.ShowLine(zone, CreatureGuid, 577089);
                    break;
            }
            Golden.MatchPackets($"Packets/PlayerUpdate/L10-World-Line-{name}", FakeWorld.Drain(subject),
                "An emote chat line (ChatFromStringId): what the subject is sent (LineAndPoseGoldenTests).");
            Golden.MatchPackets($"Packets/PlayerUpdate/L10-World-Line-{name}-Observer", FakeWorld.Drain(observer),
                "The same line: what another player on the landscape is sent (LineAndPoseGoldenTests).");
        }

        /// <summary>The creature's guid replaced by <see cref="CreatureGuid"/>.</summary>
        private static List<byte[]> WithFixedGuid(List<byte[]> packets, ulong guid)
        {
            byte[] from = BitConverter.GetBytes(guid), to = BitConverter.GetBytes(CreatureGuid);
            var kept = new List<byte[]>();
            foreach (byte[] p in packets)
            {
                byte[] copy = (byte[])p.Clone();
                for (int i = 0; i + 8 <= copy.Length; i++)
                    if (copy.AsSpan(i, 8).SequenceEqual(from))
                        to.CopyTo(copy, i);
                kept.Add(copy);
            }
            return kept;
        }

        [Theory]
        [MemberData(nameof(Poses))]
        public void World_Pose_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession subject = At(world, SubjectGuid, "Subject", 100f);
            WorldSession observer = At(world, ObserverGuid, "Observer", 104f);
            List<(uint Row, uint Max)> lifeRows = Creatures.LifeRowsForTests;
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            try
            {
                // The creature's Life asks for the landscape's height grid (none in a folder without one).
                SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                    .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = ClientTableFixtures.Folder("L10") })
                    .Build();
                TerrainHeights.TestGround = (x, z, z0) => z0 == Zone ? 1010f : null;
                Creatures.LifeRowsForTests = new List<(uint Row, uint Max)> { (4, 100000) };
                Creatures.SpawnNear(subject.Player, 3f, 0f);
                ulong creature = Creatures.NearestGuid(subject.Player, 10f);
                Assert.NotEqual(0ul, creature);
                object c = Private.Call(typeof(Creatures), "Find", creature);
                Type type = c.GetType();
                if (name != "Defaults")
                {
                    type.GetField("Story")!.SetValue(c, true);
                    type.GetField("StoryMood")!.SetValue(c, 219u);
                    type.GetField("StoryStance")!.SetValue(c, name == "MoodAndStance" ? 224u : 0u);
                }
                FakeWorld.Drain(subject);
                FakeWorld.Drain(observer);
                Private.Call(typeof(Creatures), "SendPose", subject, c);
                Golden.MatchPackets($"Packets/Ability/L10-World-Pose-{name}", WithFixedGuid(FakeWorld.Drain(subject), creature),
                    "A story creature's kept mood and stance (AbilityPlayAnim) to a player who newly sees it (LineAndPoseGoldenTests).");
                Golden.MatchPackets($"Packets/Ability/L10-World-Pose-{name}-Observer", WithFixedGuid(FakeWorld.Drain(observer), creature),
                    "The same send: what another player on the landscape is sent (LineAndPoseGoldenTests).");
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
                TerrainHeights.TestGround = null;
                Creatures.LifeRowsForTests = lifeRows;
            }
        }
    }
}
