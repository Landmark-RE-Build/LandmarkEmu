// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of OreVeins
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
// The landscape type (Zone) is a private nested class, so the table is exposed as a non-generic IDictionary (a minimal
// view: the tests empty it and put its entries back).
namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class OreVeins
    {
        /// <summary>The vein state per landscape (<c>zones</c>, as a non-generic view).</summary>
        internal static System.Collections.IDictionary ZonesForTests => zones;
    }
}
