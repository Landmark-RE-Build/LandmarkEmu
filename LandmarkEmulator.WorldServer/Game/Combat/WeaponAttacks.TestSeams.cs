// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of WeaponAttacks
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
namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponAttacks
    {
        /// <summary>The attack kind of each cast id (<c>kinds</c>; from the client's input table, null until loaded).</summary>
        internal static Dictionary<uint, Kind> KindsForTests { get => kinds; set => kinds = value; }

        /// <summary>Weapon model file name to model class (<c>modelClasses</c>; null until loaded).</summary>
        internal static Dictionary<string, uint> ModelClassesForTests { get => modelClasses; set => modelClasses = value; }

        /// <summary>(Class, attack index) to its animation (<c>classAnimations</c>; null until loaded).</summary>
        internal static Dictionary<(uint Class, uint Index), Animation> ClassAnimationsForTests { get => classAnimations; set => classAnimations = value; }

        /// <summary>Builds <c>classAnimations</c> from the client's tables (<c>LoadClassAnimations</c>).</summary>
        internal static void LoadClassAnimationsForTests() => LoadClassAnimations();
    }
}
