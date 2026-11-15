// NpcEntityFrameTests.cs: the entity faces of creatures and pets (rewrite step P7, docs/refactor-plan.md "The Player
// entity"): the kind, the guid range, and the position frame each kind's spawn packet carries.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step P7 made the creature (Creatures.Creature) and the pet (Pets.Pet) <see cref="NpcEntity"/>s. Before an entity's
    /// <see cref="IEntity.Position"/> can mean the LOCAL frame, the kind's own packets must carry it that way: both send
    /// their position in AddLightweightNpc as it is, without <see cref="WorldFrame.RemoteOffset"/>, and the same position
    /// in their movement bodies. These cases spawn one of each next to a player at local (100, 1010, 100) and check the
    /// entity face, its spawn packet (<see cref="ISpawnable.BuildLightweight"/>, the builder the system sends) and, for a
    /// creature, the full upgrade and the hit points.
    /// </summary>
    public sealed class NpcEntityFrameTests
    {
        private const uint Zone = 9871;
        private static readonly Vector3 Local = new(100f, 1010f, 100f);

        private static WorldSession Subject(FakeWorld world)
        {
            WorldSession s = world.Session(0x7D80_0100, "Subject");
            var character = s.CharacterForTests;
            character.ZoneId = Zone;
            (character.PositionX, character.PositionY, character.PositionZ) = (Local.X, Local.Y, Local.Z);
            return s;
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

        /// <summary>The spawn packet's position is the entity's, as it is (local frame, no remote offset).</summary>
        private static void AssertLocalSpawn(IEntity entity, PlayerUpdateAddLightweightNpc spawn)
        {
            Assert.Equal(new Vector4(entity.Position, 1f), spawn.Position);
            Assert.Equal(entity.Guid, spawn.Guid);
            Assert.Equal(entity.TransientId, spawn.TransientId);
            Assert.True(Vector3.Distance(entity.Position, Local) < 10f, $"{entity.Kind} at {entity.Position}: not next to the player's local position");
            Assert.Equal(Zone, entity.ZoneId);
        }

        [Fact]
        public void Creature_IsALocalFrameEntity()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession subject = Subject(world);
            PlayerManager.PlayersForTests.Add(subject.Player);
            try
            {
                OnFlatGround(() =>
                {
                    Creatures.SpawnNear(subject.Player, 3f, 0f);
                    ulong guid = Creatures.NearestGuid(subject.Player, 10f);
                    object c = Private.Call(typeof(Creatures), "Find", guid);
                    Assert.True(c is IEntity, "a creature is an IEntity");
                    var entity = (IEntity)c;
                    Assert.Equal(EntityKind.Creature, entity.Kind);
                    Assert.True(EntityGuids.IsCreature(entity.Guid));
                    Assert.Equal((EntityKind?)entity.Kind, EntityGuids.KindOf(entity.Guid));
                    AssertLocalSpawn(entity, Assert.IsType<PlayerUpdateAddLightweightNpc>(((ISpawnable)c).BuildLightweight()));
                    Assert.Equal(entity.TransientId, Assert.IsType<PlayerUpdateLightweightToFullNpc>(((ISpawnable)c).BuildFull()).TransientId);
                    var living = (ILiving)c;
                    Assert.False(living.IsDead);
                    Assert.True(living.MaxHealth > 0);
                    Assert.Equal(living.MaxHealth, living.Health);
                    Assert.Equal(Vector3.Zero, ((IMobile)c).Velocity);
                });
            }
            finally
            {
                PlayerManager.PlayersForTests.Remove(subject.Player);
            }
        }

        [Fact]
        public void Pet_IsALocalFrameEntity()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession subject = Subject(world);
            PlayerManager.PlayersForTests.Add(subject.Player);
            try
            {
                OnFlatGround(() =>
                {
                    Pets.Summon(subject.Player, Pets.Kinds[0]);
                    object pet = Private.Keyed(typeof(Pets), "pets")[subject];
                    Assert.True(pet is IEntity, "a pet is an IEntity");
                    var entity = (IEntity)pet;
                    Assert.Equal(EntityKind.Pet, entity.Kind);
                    Assert.True(EntityGuids.IsPet(entity.Guid));
                    Assert.Equal((EntityKind?)entity.Kind, EntityGuids.KindOf(entity.Guid));
                    AssertLocalSpawn(entity, Assert.IsType<PlayerUpdateAddLightweightNpc>(((ISpawnable)pet).BuildLightweight()));
                    Assert.Null(((ISpawnable)pet).BuildFull());
                    Assert.False(pet is ILiving);
                });
            }
            finally
            {
                Pets.Leave(subject.Player);
                PlayerManager.PlayersForTests.Remove(subject.Player);
            }
        }
    }
}
