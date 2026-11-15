// PlayerUpdateSendGoldenTests.cs: send-site goldens of the PlayerUpdate 0x26 subs lane L10's files send (AFK 0x57,
// UpdateTemporaryAppearance 0x09 / RemoveTemporaryAppearance 0x0A, RequestAnimationSelection 0x65 from Emotes and
// Creatures, UpdateHitpoints 0x03, CombatResourceEvent 0x67 and a creature's spawn), recorded on the code before those
// subs moved onto their models (rewrite Phase 4 lane L10, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// PlayerUpdate 0x26 sends of lane L10's systems: each <c>Golden/Packets/PlayerUpdate/L10-World-Send-&lt;case&gt;.hex</c>
    /// holds what the subject is sent and <c>L10-World-Send-&lt;case&gt;-Observer.hex</c> what another player on the
    /// landscape is sent. A creature's guid comes from a process-wide counter, so its eight bytes are replaced by a fixed
    /// value (<see cref="CreatureGuid"/>) before the match, and only the PlayerUpdate packets of a creature case are kept
    /// (its Life records carry a clock sequence).
    /// </summary>
    public sealed class PlayerUpdateSendGoldenTests
    {
        private const ulong SubjectGuid = 0x7D80_0B01, ObserverGuid = 0x7D80_0B02;
        private const ulong CreatureGuid = 0x7D80_0BCC;
        private const uint Zone = 9871;

        public static IEnumerable<object[]> Sends => new[]
        {
            "AfkOn", "AfkOff", "AfkIntroduce",
            "TemporaryAppearanceSet", "TemporaryAppearanceRemove", "TemporaryAppearanceOwn",
            "EmotePose", "EmoteMood", "EmoteLoop", "EmoteSingle", "EmoteFacing", "EmoteIntroduce", "EmoteMoved",
            "CreatureSpawn", "CreatureHitpoints", "CreatureAnimState", "CreatureSelection", "CreatureCombatEvent", "CreatureFull",
        }.Select(c => new object[] { c });

        private static WorldSession At(FakeWorld world, ulong guid, string name, float x)
        {
            WorldSession s = world.Session(guid, name);
            var character = s.CharacterForTests;
            character.ZoneId = Zone;
            (character.PositionX, character.PositionY, character.PositionZ) = (x, 1010f, 100f);
            return s;
        }

        /// <summary>The creature's guid replaced by <see cref="CreatureGuid"/>, and only the PlayerUpdate packets.</summary>
        private static List<byte[]> CreaturePackets(List<byte[]> packets, ulong guid)
        {
            byte[] from = BitConverter.GetBytes(guid), to = BitConverter.GetBytes(CreatureGuid);
            var kept = new List<byte[]>();
            foreach (byte[] p in packets.Where(p => p.Length >= 2 && p[0] == 0x26 && p[1] == 0x00))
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
        [MemberData(nameof(Sends))]
        public void World_Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession subject = At(world, SubjectGuid, "Subject", 100f);
            WorldSession observer = At(world, ObserverGuid, "Observer", 104f);
            PlayerManager.PlayersForTests.Add(subject.Player);
            PlayerManager.PlayersForTests.Add(observer.Player);
            var zone = new[] { subject.Player, observer.Player };
            List<(uint Row, uint Max)> lifeRows = Creatures.LifeRowsForTests;
            ulong creature = 0;
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            try
            {
                switch (name)
                {
                    case "AfkOn":
                        Afk.Toggle(subject.Player);
                        break;
                    case "AfkOff":
                        Afk.Toggle(subject.Player);
                        FakeWorld.Drain(subject);
                        FakeWorld.Drain(observer);
                        Afk.Toggle(subject.Player);
                        break;
                    case "AfkIntroduce":
                        Afk.Toggle(subject.Player);
                        FakeWorld.Drain(subject);
                        FakeWorld.Drain(observer);
                        Afk.Introduce(observer.Player, subject.Player);
                        Afk.Introduce(subject.Player, observer.Player);              // not away: nothing
                        break;
                    case "TemporaryAppearanceSet":
                        TemporaryAppearance.Set(subject.Player, 0x7D09);
                        break;
                    case "TemporaryAppearanceRemove":
                        TemporaryAppearance.Set(subject.Player, 0);
                        break;
                    case "TemporaryAppearanceOwn":
                        subject.Player.TemporaryAppearanceModel = 0x7D09;
                        TemporaryAppearance.SendOwn(subject.Player);
                        TemporaryAppearance.SendOwn(observer.Player);         // no look: nothing
                        break;
                    case "EmotePose":
                        Emotes.ShowPose(subject.Player, 224, zone);
                        Emotes.ShowPose(subject.Player, 223, zone);
                        break;
                    case "EmoteMood":
                        Emotes.ShowMood(subject.Player, 219, zone);
                        Emotes.ShowMood(subject.Player, 218, zone);
                        break;
                    case "EmoteLoop":
                        Emotes.ShowLoop(subject.Player, 236, zone);
                        Emotes.ShowLoop(subject.Player, 253, zone);
                        break;
                    case "EmoteSingle":
                        Emotes.Play(subject.Player, 217, null, true, zone);
                        break;
                    case "EmoteFacing":
                        Emotes.Play(subject.Player, 217, new System.Numerics.Vector3(110f, 1010f, 100f), true, zone);
                        break;
                    case "EmoteIntroduce":
                        Emotes.ShowPose(subject.Player, 224, zone);
                        Emotes.ShowMood(subject.Player, 219, zone);
                        Emotes.ShowLoop(subject.Player, 236, zone);
                        FakeWorld.Drain(subject);
                        FakeWorld.Drain(observer);
                        Emotes.IntroducePose(observer.Player, subject.Player);
                        Emotes.IntroducePose(subject.Player, subject.Player);        // self: nothing
                        break;
                    case "EmoteMoved":
                        observer.CharacterForTests.PositionX = 400f;   // out of range when the pose starts
                        Emotes.ShowPose(subject.Player, 224, zone);
                        FakeWorld.Drain(subject);
                        FakeWorld.Drain(observer);
                        Emotes.Moved(observer.Player, new System.Numerics.Vector3(104f, 1010f, 100f), () => zone);
                        break;
                    default:
                        // The creature's Life asks for the landscape's height grid (none in a folder without one).
                        SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                            .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = ClientTableFixtures.Folder("L10") })
                            .Build();
                        TerrainHeights.TestGround = (x, z, z0) => z0 == Zone ? 1010f : null;
                        Creatures.LifeRowsForTests = new List<(uint Row, uint Max)> { (4, 100000) };
                        Creatures.SpawnNear(subject.Player, 3f, 0f);
                        creature = Creatures.NearestGuid(subject.Player, 10f);
                        Assert.NotEqual(0ul, creature);
                        object c = Private.Call(typeof(Creatures), "Find", creature);
                        // What the creature stream does for a region it shows (it needs a landscape with a height grid):
                        // the region is noted as sent to both players, and the creature's spawn packets go out.
                        long region = (long)c.GetType().GetField("RegionKey")!.GetValue(c)!;
                        PlayerKeyed sent = Private.Keyed(typeof(Creatures), "sent");
                        foreach (Player s in zone)
                        {
                            sent[s] = new HashSet<long> { region };
                            Private.Call(typeof(Creatures), "SendSpawn", s, c);
                        }
                        if (name != "CreatureSpawn")
                        {
                            FakeWorld.Drain(subject);
                            FakeWorld.Drain(observer);
                        }
                        if (name == "CreatureHitpoints")
                            Private.Call(typeof(Creatures), "SendHitpoints", c, 7u);
                        else if (name == "CreatureAnimState")
                            Private.Call(typeof(Creatures), "SendNpcAnimState", subject, c);
                        else if (name == "CreatureSelection")
                            Private.Call(typeof(Creatures), "PlaySelection", c, 4u);
                        else if (name == "CreatureFull")
                            Assert.True(Creatures.SendFull(subject.Player, creature), "the creature is one of ours");
                        else if (name == "CreatureCombatEvent")
                        {
                            Creatures.SendCombatEvent(subject.Player, SubjectGuid, creature, 9, 0x7D67);
                            Creatures.SendCombatEvent(subject.Player, SubjectGuid, creature, 0);   // no damage: nothing
                        }
                        break;
                }
                List<byte[]> own = FakeWorld.Drain(subject), seen = FakeWorld.Drain(observer);
                if (creature != 0)
                {
                    own = CreaturePackets(own, creature);
                    seen = CreaturePackets(seen, creature);
                }
                Golden.MatchPackets($"Packets/PlayerUpdate/L10-World-Send-{name}", own,
                    "PlayerUpdate 0x26 sends of lane L10's systems: what the subject is sent (PlayerUpdateSendGoldenTests).");
                Golden.MatchPackets($"Packets/PlayerUpdate/L10-World-Send-{name}-Observer", seen,
                    "The same send: what another player on the landscape is sent (PlayerUpdateSendGoldenTests).");
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
                TerrainHeights.TestGround = null;
                Creatures.LifeRowsForTests = lifeRows;
                Afk.Forget(subject.Player);
                Emotes.Forget(subject.Player);
                Emotes.Forget(observer.Player);
                PlayerManager.PlayersForTests.Remove(subject.Player);
                PlayerManager.PlayersForTests.Remove(observer.Player);
            }
        }
    }
}
