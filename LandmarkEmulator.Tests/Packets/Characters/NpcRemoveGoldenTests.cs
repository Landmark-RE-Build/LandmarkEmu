// NpcRemoveGoldenTests.cs: send-site goldens of the PlayerUpdate 0x26 RemovePlayer a creature and a pet send when they
// leave a client's view (rewrite step P7: the sites move to EntityPackets.Remove; recorded on the code before, commit A).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// One RemovePlayer per NPC kind: <c>Golden/Packets/PlayerUpdate/L10-World-Remove-Creature.hex</c> is what a player is
    /// sent when a creature leaves their view (Creatures.RemoveFor, the stream's removal), and
    /// <c>L10-World-Remove-Pet[-Observer].hex</c> what the owner and another player on the landscape are sent when the owner
    /// dismisses their pet (Pets.Dismiss: the owner's buff icon off, the pet removed for every viewer). A creature's guid
    /// comes from a process-wide counter, so its eight bytes are replaced by a fixed value (<see cref="CreatureGuid"/>).
    /// </summary>
    public sealed class NpcRemoveGoldenTests
    {
        private const uint Zone = 9871;
        private const ulong SubjectGuid = 0x7D80_0200, ObserverGuid = 0x7D80_0201, CreatureGuid = 0x7D80_0BCC;

        private static WorldSession At(FakeWorld world, ulong guid, string name, float x)
        {
            WorldSession s = world.Session(guid, name);
            var character = s.CharacterForTests;
            character.ZoneId = Zone;
            (character.PositionX, character.PositionY, character.PositionZ) = (x, 1010f, 100f);
            return s;
        }

        /// <summary>The packets with the creature's guid replaced by <see cref="CreatureGuid"/>.</summary>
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

        /// <summary>Runs <paramref name="body"/> on a landscape with flat ground at y 1010 and the lane's fixture folder.</summary>
        private static void OnFlatGround(Action body)
        {
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            List<(uint Row, uint Max)> lifeRows = Creatures.LifeRowsForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = ClientTableFixtures.Folder("L10") })
                .Build();
            TerrainHeights.TestGround = (x, z, zone) => zone == Zone ? 1010f : null;
            Creatures.LifeRowsForTests = new List<(uint Row, uint Max)> { (4, 100000) };
            try
            {
                body();
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
                TerrainHeights.TestGround = null;
                Creatures.LifeRowsForTests = lifeRows;
            }
        }

        [Fact]
        public void Creature_Remove_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession subject = At(world, SubjectGuid, "Subject", 100f);
            PlayerManager.PlayersForTests.Add(subject.Player);
            try
            {
                OnFlatGround(() =>
                {
                    Creatures.SpawnNear(subject.Player, 3f, 0f);
                    ulong guid = Creatures.NearestGuid(subject.Player, 10f);
                    Assert.NotEqual(0ul, guid);
                    FakeWorld.Drain(subject);
                    Private.Call(typeof(Creatures), "RemoveFor", subject, guid);
                    Golden.MatchPackets("Packets/PlayerUpdate/L10-World-Remove-Creature", WithFixedGuid(FakeWorld.Drain(subject), guid),
                        "A creature leaving a player's view (Creatures.RemoveFor): what the player is sent (NpcRemoveGoldenTests).");
                });
            }
            finally
            {
                PlayerManager.PlayersForTests.Remove(subject.Player);
            }
        }

        [Fact]
        public void Pet_Dismiss_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession subject = At(world, SubjectGuid, "Subject", 100f);
            WorldSession observer = At(world, ObserverGuid, "Observer", 104f);
            PlayerManager.PlayersForTests.Add(subject.Player);
            PlayerManager.PlayersForTests.Add(observer.Player);
            try
            {
                OnFlatGround(() =>
                {
                    Pets.Summon(subject.Player, Pets.Kinds[0]);
                    FakeWorld.Drain(subject);
                    FakeWorld.Drain(observer);
                    Pets.Dismiss(subject.Player);
                    Golden.MatchPackets("Packets/PlayerUpdate/L10-World-Remove-Pet", FakeWorld.Drain(subject),
                        "The owner dismissing their pet (Pets.Dismiss): what the owner is sent (NpcRemoveGoldenTests).");
                    Golden.MatchPackets("Packets/PlayerUpdate/L10-World-Remove-Pet-Observer", FakeWorld.Drain(observer),
                        "The same dismissal: what another player on the landscape is sent (NpcRemoveGoldenTests).");
                });
            }
            finally
            {
                Pets.Leave(subject.Player);
                PlayerManager.PlayersForTests.Remove(subject.Player);
                PlayerManager.PlayersForTests.Remove(observer.Player);
            }
        }
    }
}
