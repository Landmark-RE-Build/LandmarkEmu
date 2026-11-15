// ConstructionTerrain.cs: the terrain service the Construction and TerrainCell family goldens run against (Phase 4 lane
// L7), so what they record does not depend on which test connected one before them.
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// A fresh in-process terrain service for one golden (no build sites), and a landscape no other test edits
    /// (<see cref="Zone"/>), so every cell there is the generated ground. The environment server is a process-wide
    /// stand-in that FakeWorld's reset leaves alone (Support/SweepEnvironment explains why): <see cref="Use"/> connects its
    /// own and puts back the previous one and the two hooks its constructor sets.
    /// </summary>
    internal static class ConstructionTerrain
    {
        /// <summary>The landscape the L7 family goldens put their players on.</summary>
        public const uint Zone = 0x7D7400;

        public static IDisposable Use()
        {
            IEnvironmentServer before = EnvironmentServer.InstanceForTests;
            var sitesIn = OreVeins.SitesIn;
            var copiesChanged = TerrainLod.CopiesChanged;
            EnvironmentServer.Connect(new LocalEnvironmentServer((z, min, max) => new()));
            return new Scope(() =>
            {
                EnvironmentServer.InstanceForTests = before;
                OreVeins.SitesIn = sitesIn;
                TerrainLod.CopiesChanged = copiesChanged;
            });
        }

        /// <summary>A session of <paramref name="world"/> on <see cref="Zone"/>.</summary>
        public static WorldSession Session(FakeWorld world, ulong guid, string name)
        {
            WorldSession session = world.Session(guid, name);
            session.CharacterForTests.ZoneId = Zone;
            return session;
        }

        private sealed class Scope : IDisposable
        {
            private Action undo;
            public Scope(Action undo) => this.undo = undo;
            public void Dispose()
            {
                undo?.Invoke();
                undo = null;
            }
        }
    }
}
