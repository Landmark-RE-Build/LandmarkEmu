// Test seams of Db (docs/refactor-plan.md, "Phase 1 safety nets": internal *ForTests accessors, game code never calls them).

namespace LandmarkEmulator.WorldServer
{
    public static partial class Db
    {
        /// <summary>The world database the tests' stand-ins put in place (FakeWorld, PlayerGoldenDatabase).</summary>
        internal static WorldDatabase WorldForTests { get => World; set => World = value; }
    }
}
