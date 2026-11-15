// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of PropSettings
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
namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class PropSettings
    {
        /// <summary>The prop setting definitions by id (<c>definitions</c>; loaded on first use).</summary>
        internal static Dictionary<uint, Definition> DefinitionsForTests { get => definitions; set => definitions = value; }

        /// <summary>The settings each prop kind offers (<c>settingsByKind</c>, made from Defs.PropSettingRows).</summary>
        internal static Dictionary<object, uint[]> SettingsByKindForTests => settingsByKind;
    }
}
