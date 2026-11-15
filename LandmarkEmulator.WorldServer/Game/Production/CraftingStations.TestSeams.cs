// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of CraftingStations that the
// tests read (the S0 static-table goldens, rewrite Phase 4 lane L5). The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads its member); game code never calls them. Adding
// them changed no existing method.
namespace LandmarkEmulator.WorldServer.Game.Production
{
    public static partial class CraftingStations
    {
        /// <summary>Props whose station is not the one their name gives (<c>propOverrides</c>).</summary>
        internal static Dictionary<uint, uint> PropOverridesForTests => propOverrides;
    }
}
