// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of WeaponCombat
// that the client-table tests (Rules/CombatClientTableTests, step S10) read or replace. The test assembly sees
// internal members (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them.
namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        /// <summary>The StatMultiplier rows of AbilityParameterDefinitions.txt, read from the file now.</summary>
        internal static Dictionary<uint, (uint Stat, float Factor, float Add)> LoadParameterRowsForTests() => LoadParameterRows();

        /// <summary>The projectile speeds by row (<c>rowSpeeds</c>, built on first use; null until then).</summary>
        internal static Dictionary<uint, float> RowSpeedsForTests { get => rowSpeeds; set => rowSpeeds = value; }

        /// <summary>A ProjectileDefinitions row's speed (<c>ProjectileSpeed</c>; builds <c>rowSpeeds</c> on first use).</summary>
        internal static float ProjectileSpeedForTests(uint row) => ProjectileSpeed(row);
    }
}
