// FixturesEntityTests.cs: the placed prop as an entity of the client's world (rewrite step P7, docs/refactor-plan.md
// "The Player entity"): its position frame, checked before the adoption relies on it, and its spawn packets.
namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Props.PlacedProp implements <see cref="IEntity"/> and <see cref="ISpawnable"/> from its spawn packet. The entity
    /// interfaces promise a LOCAL-frame position (the PositionUpdate channel's frame, the player's own); a prop's spawn
    /// position could have been in the remote frame (step P7's per-kind check). It is not: a prop the server makes at a
    /// player's feet has the player's own position, and the stream measures props against players with no offset.
    /// </summary>
    public sealed class FixturesEntityTests
    {
        private const ulong Owner = 0x7DB0_0001;
        private const uint PropId = 0x7DB1, Model = 0x7DB2;

        [Fact]
        public void PlacedProp_PositionIsInThePlayersLocalFrame()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            var at = new Vector3(1234.5f, 1010.25f, 987.75f);
            Props.PlacedProp prop = Private.Call<Props.PlacedProp>(typeof(Props), "Create", owner, PropId, Model, 0u, at);
            try
            {
                IEntity entity = prop;
                Assert.Equal(at, entity.Position);
                Assert.Equal(prop.Spawn.Guid, entity.Guid);
                Assert.Equal(prop.Spawn.TransientId, entity.TransientId);
                Assert.Equal(owner.Player.ZoneId, entity.ZoneId);
                Assert.Equal(EntityKind.Prop, entity.Kind);
                // Not the remote frame: the remote offset is millions of metres, the spawn carries the local position.
                Assert.True(Vector3.Distance(entity.Position, WorldFrame.ToRemote(at)) > 1000f);
            }
            finally
            {
                LandmarkEmulator.Tests.Packets.PlacedProps.Remove(new[] { prop });
            }
        }

        [Fact]
        public void PlacedProp_SpawnsAsTheStreamSendsIt()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            Props.PlacedProp prop = Private.Call<Props.PlacedProp>(typeof(Props), "Create", owner, PropId, Model, 0u, new Vector3(1f, 2f, 3f));
            try
            {
                ISpawnable spawnable = prop;
                Assert.Same(prop.Spawn, spawnable.BuildLightweight());
                Assert.Equal(Wire.Write(new PlayerUpdateLightweightToFullProp { TransientId = prop.Spawn.TransientId }),
                    Wire.Write(spawnable.BuildFull()));
                Assert.Equal(Wire.Write(new PlayerUpdateRemovePlayer { Guid = prop.Spawn.Guid }), Wire.Write(EntityPackets.Remove(prop.Spawn.Guid)));
            }
            finally
            {
                LandmarkEmulator.Tests.Packets.PlacedProps.Remove(new[] { prop });
            }
        }
    }
}
