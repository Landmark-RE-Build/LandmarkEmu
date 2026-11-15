// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of StoryTools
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
namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        /// <summary>The Link kind of each prop definition seen so far (<c>kindCache</c>; a null kind = no events or actions). Lock it as the game does.</summary>
        internal static Dictionary<uint, Kind> KindCacheForTests => kindCache;

        /// <summary>The creature spawner's Link kind (<c>spawnerKind</c>).</summary>
        internal static Kind SpawnerKindForTests => spawnerKind;

        /// <summary>The prop definitions that are creature props (<c>creatureProps</c>; from the client's tables, null until loaded).</summary>
        internal static HashSet<uint> CreaturePropsForTests { get => creatureProps; set => creatureProps = value; }

        /// <summary>Whether the story links were loaded (<c>loaded</c>).</summary>
        internal static bool LoadedForTests { get => loaded; set => loaded = value; }

        /// <summary>The story-tool kinds by prop id (<c>kindsById</c>, a hard-coded table).</summary>
        internal static Dictionary<uint, Kind> KindsByIdForTests => kindsById;
    }
}
