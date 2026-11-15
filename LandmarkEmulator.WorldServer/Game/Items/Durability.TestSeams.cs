// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Durability that
// the client-table reader tests read or replace (step S10 of the rework). The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member); game code never calls
// them.
namespace LandmarkEmulator.WorldServer.Game.Items
{
    public static partial class Durability
    {
        /// <summary>The durability sets by id (<c>Sets</c>, read from DurabilitySet.txt on first use; values are a private record).</summary>
        internal static System.Collections.IDictionary SetsForTests => Sets;

        /// <summary>The cache behind <c>Sets</c> (<c>sets</c>): null makes the next read load the table again.</summary>
        internal static object SetsCacheForTests { get => sets; set => sets = (Dictionary<uint, Set>)value; }
    }
}
