// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Unlockers that
// the client-table reader tests read or replace (step S10 of the rework). The test assembly sees internal members
// (InternalsVisibleTo in the project file).
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them.
namespace LandmarkEmulator.WorldServer.Game.Items
{
    public static partial class Unlockers
    {
        /// <summary>CharacterCreateOptions by id (<c>options</c>, made by <c>Ensure</c>; null until then).</summary>
        internal static Dictionary<uint, (bool DefaultUnlocked, uint Item)> OptionsCacheForTests { get => options; set => options = value; }

        /// <summary>Item → the options and tints it unlocks (<c>grants</c>, made by <c>Ensure</c>; null makes it run again).</summary>
        internal static Dictionary<uint, (uint[] Options, uint[] Tints)> GrantsCacheForTests { get => grants; set => grants = value; }

        /// <summary>Reads the tables and makes <c>options</c> and <c>grants</c> once (<c>Ensure</c>).</summary>
        internal static void EnsureForTests() => Ensure();

        /// <summary>ArtTintGroupUnlock: group to unlocking item (<c>tintGroupItem</c>).</summary>
        internal static Dictionary<uint, uint> TintGroupItemForTests => tintGroupItem;

        /// <summary>ArtTintGroupUnlockTint: group to tints (<c>tintGroupTints</c>).</summary>
        internal static Dictionary<uint, uint[]> TintGroupTintsForTests => tintGroupTints;
    }
}
