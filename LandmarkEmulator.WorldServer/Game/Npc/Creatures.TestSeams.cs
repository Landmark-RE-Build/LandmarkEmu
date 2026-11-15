// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of Creatures
// that the tests read or replace. The test assembly sees internal members (InternalsVisibleTo in
// LandmarkEmulator.WorldServer.csproj).
//
// Why they exist: the tests used to reach this state by reflection, with the member name as a string. The server
// rework moves and renames such members, and a string lookup then fails only when the test runs. With these accessors
// the tests name the member at compile time: a step that moves the field re-points the accessor (one line here), or
// the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its field); game code never calls them.
// Adding them changed no existing method (checked with tools/refactor/IlCompare).
namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>The (row, max) pairs of the creature life table (<c>lifeRows</c>; from the client's tables, null until loaded).</summary>
        internal static List<(uint Row, uint Max)> LifeRowsForTests { get => lifeRows; set => lifeRows = value; }

        /// <summary>The creature kinds by name (<c>kindsByName</c>, a hard-coded table of a private record: typed object, the tests only dump it).</summary>
        internal static object KindsByNameForTests => kindsByName;

        /// <summary>The dev spawn's named kinds (<c>namedDevKinds</c>, a hard-coded table).</summary>
        internal static (string Id, string Name)[] NamedDevKindsForTests => namedDevKinds;
    }
}
