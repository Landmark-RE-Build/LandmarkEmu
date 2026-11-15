// Test reset of Gathering (docs/refactor-plan.md, Part 1 step 1a-det).
//
// Puts the class's run-time statics back to the values a freshly started server has, so every test that resets the
// world (FakeWorld does, through LandmarkEmulator.Tests/Support/WorldReset.cs) starts from the same state, whatever
// ran before it. That is what makes a golden (recorded server output) the same in any test order.
//
// What is reset: state of the running game (per session, per character, per entity), timers and id counters.
// What is not: tables loaded from the client's files or the database, settings, and data the world-preparation
// pipelines build once (docs/refactor-plan.md lists both).
//
// Rules: one internal static ResetForTests() per class, made only of 'field.Clear();' and 'field = <start value>;'
// statements, where the start value is the field's own initialiser; game code never calls it. Thread safety: it runs
// on the test thread between tests, when no game work is running.
namespace LandmarkEmulator.WorldServer.Game.Production
{
    public static partial class Gathering
    {
        /// <summary>Back to the start-up state (test runs only; see the file header).</summary>
        internal static void ResetForTests()
        {
            harvestTargets.Clear();
            empty.Clear();
            rolled.Clear();
            censuses.Clear();
            censusRequested.Clear();
            censusDone.Clear();
            respawns.Clear();
            recentlyFelled.Clear();
            nextRespawnCheck = default;
            nextFelledPrune = default;
            generationLeft = long.MaxValue;
            nextGenerationRefill = default;
            regions.Clear();
            gathered.Clear();
            sent.Clear();
            lastUpdate.Clear();
            nextTrim = default;
            nextSave = default;
            lastWrongTool.Clear();
        }
    }
}
