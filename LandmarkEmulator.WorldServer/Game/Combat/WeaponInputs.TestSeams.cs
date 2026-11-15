// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of WeaponInputs
// that the client-table tests (Rules/CombatClientTableTests, step S10) call. The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them.
namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponInputs
    {
        /// <summary>Every input system's slots, walked from the client's tables now (<c>Load</c>).</summary>
        internal static Dictionary<uint, IReadOnlyList<Slot>> LoadForTests() => Load();
    }
}
