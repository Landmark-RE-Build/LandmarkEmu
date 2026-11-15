// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of LandscapeContinents
// that the Phase 1 goldens read or replace. The test assembly sees internal members (InternalsVisibleTo in the
// project file).
//
// Why they exist: the golden harnesses used to reach this state by reflection, with the member name as a string. The
// server rework moves and renames such members, and a string lookup then fails only when the test runs. With these
// accessors the tests name the member at compile time: a step that moves the field re-points the accessor (one line
// here), or the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them. Adding them changed no existing method (checked with tools/refactor/IlCompare).
namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class LandscapeContinents
    {
        /// <summary>The per-landscape continent tables, filled on first use (<c>tables</c>).</summary>
        internal static Dictionary<string, Dictionary<uint, uint>> TablesForTests => tables;

        /// <summary>The per-landscape newbie areas, filled on first use (<c>newbie</c>).</summary>
        internal static Dictionary<string, HashSet<uint>> NewbieForTests => newbie;
    }
}
