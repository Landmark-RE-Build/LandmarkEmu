// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Consumables that the
// tests read (the S0 static-table goldens, rewrite Phase 4 lane L5). The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads its member); game code never calls them. Adding
// them changed no existing method.
namespace LandmarkEmulator.WorldServer.Game.Items
{
    public static partial class Consumables
    {
        /// <summary>The item abilities with a cooldown (<c>cooldowns</c>).</summary>
        internal static Dictionary<uint, float> CooldownsForTests => cooldowns;

        /// <summary>The raw ores the Ore Prospector finds (<c>ores</c>).</summary>
        internal static HashSet<uint> OresForTests => ores;

        /// <summary>The gems the Ground Sounder finds (<c>gems</c>).</summary>
        internal static HashSet<uint> GemsForTests => gems;

        /// <summary>The drink abilities (<c>Drinks</c>).</summary>
        internal static HashSet<uint> DrinksForTests => Drinks;

        /// <summary>The tools that show the vein overlay (<c>veinSeers</c>).</summary>
        internal static HashSet<uint> VeinSeersForTests => veinSeers;
    }
}
