// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Vaults that the
// tests read (the S0 static-table goldens, rewrite Phase 4 lane L5). The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads its member); game code never calls them. Adding
// them changed no existing method.
namespace LandmarkEmulator.WorldServer.Game.Items
{
    public static partial class Vaults
    {
        /// <summary>The vault props (<c>vaultProps</c>).</summary>
        internal static HashSet<uint> VaultPropsForTests => vaultProps;
    }
}
