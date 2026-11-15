// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Crafting that the
// tests read (the S0 static-table goldens, rewrite Phase 4 lane L5). The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads its member); game code never calls them. Adding
// them changed no existing method.
namespace LandmarkEmulator.WorldServer.Game.Production
{
    public static partial class Crafting
    {
        /// <summary>The stations whose window the client opens itself (<c>UiStations</c>).</summary>
        internal static HashSet<uint> UiStationsForTests => UiStations;

        /// <summary>The players with a repair window open, and where they opened it (<c>openRepairWindows</c>).</summary>
        internal static IReadOnlyDictionary<Player, System.Numerics.Vector3> OpenRepairWindowsForTests => openRepairWindows;
    }
}
