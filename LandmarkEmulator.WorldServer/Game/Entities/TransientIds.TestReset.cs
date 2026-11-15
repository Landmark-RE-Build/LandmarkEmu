// Test reset of TransientIds (docs/refactor-plan.md, Part 1 step 1a-det; the counter came from PlayerManager in step
// P1a).
//
// Puts the counter back to the value a freshly started server has, so every test that resets the world (FakeWorld does,
// through LandmarkEmulator.Tests/Support/WorldReset.cs) starts from the same state, whatever ran before it.
//
// Rules: one internal static ResetForTests() per class, made only of 'field.Clear();' and 'field = <start value>;'
// statements, where the start value is the field's own initialiser; game code never calls it. Thread safety: it runs
// on the test thread between tests, when no game work is running.
namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public static partial class TransientIds
    {
        /// <summary>Back to the start-up state (test runs only; see the file header).</summary>
        internal static void ResetForTests()
        {
            next = default;
        }
    }
}
