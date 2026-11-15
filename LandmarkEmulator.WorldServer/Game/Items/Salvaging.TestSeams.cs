// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Salvaging that
// the client-table reader tests read or replace (step S10 of the rework). The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member); game code never calls
// them.
namespace LandmarkEmulator.WorldServer.Game.Items
{
    public static partial class Salvaging
    {
        /// <summary>Crafting category group → item categories (<c>CategoryGroups</c>, read from the client's table on first use).</summary>
        internal static Dictionary<uint, HashSet<uint>> CategoryGroupsForTests => CategoryGroups;

        /// <summary>The cache behind <c>CategoryGroups</c> (<c>categoryGroups</c>): null makes the next read load the table again.</summary>
        internal static Dictionary<uint, HashSet<uint>> CategoryGroupsCacheForTests { get => categoryGroups; set => categoryGroups = value; }
    }
}
