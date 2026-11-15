// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of ContentTables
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
// The snapshot's type (Snapshot) is a private nested class, so the accessor is typed object (a minimal view: the tests
// only save the loaded tables and put them back).
namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class ContentTables
    {
        /// <summary>The loaded tables (<c>current</c>, a private <c>Snapshot</c>; typed object, see the header).</summary>
        internal static object CurrentForTests { get => current; set => current = (Snapshot)value; }
    }
}
