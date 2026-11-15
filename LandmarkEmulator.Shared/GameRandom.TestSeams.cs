// Test seams (docs/refactor-plan.md, Part 1 steps P0a and 1a-det): internal accessors over private state of
// GameRandom that the tests set. The test assembly sees internal members (InternalsVisibleTo in
// LandmarkEmulator.Shared.csproj).
//
// Why it exists: goldens (recorded server output) can only match run after run when the game's random numbers come
// from a generator the test seeded. LandmarkEmulator.Tests/Support/SeededRandom.cs is such a generator; a test installs
// it here and puts the production default back (null) when it is done (FakeWorld does both).
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its field); game code never calls them.
namespace LandmarkEmulator.Shared
{
    public static partial class GameRandom
    {
        /// <summary>The installed seeded generator (null = <see cref="Random.Shared"/>, as in production).</summary>
        internal static Random SeededForTests { get => seeded; set => seeded = value; }
    }
}
