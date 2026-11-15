// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Props
// that the Phase 1 goldens read or replace. The test assembly sees internal members (InternalsVisibleTo in the
// project file).
//
// Why they exist: the golden harnesses used to reach this state by reflection, with the member name as a string. The
// server rework moves and renames such members, and a string lookup then fails only when the test runs. With these
// accessors the tests name the member at compile time: a step that moves the field re-points the accessor (one line
// here), or the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them. Adding them changed no existing method (checked with tools/refactor/IlCompare).
namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>The lock around the placed props and their indexes (<c>sync</c>).</summary>
        internal static object SyncForTests => sync;

        /// <summary>Every placed prop (<c>props</c>; under <see cref="SyncForTests"/>).</summary>
        internal static List<PlacedProp> PropsForTests => props;

        /// <summary>Placed props by guid (<c>byGuid</c>; under <see cref="SyncForTests"/>).</summary>
        internal static Dictionary<ulong, PlacedProp> ByGuidForTests => byGuid;

        /// <summary>Lists a prop in its stream region (<c>IndexLocked</c>; under <see cref="SyncForTests"/>).</summary>
        internal static void IndexLockedForTests(PlacedProp p) => IndexLocked(p);

        /// <summary>Takes a prop out of its stream region (<c>UnindexLocked</c>; under <see cref="SyncForTests"/>).</summary>
        internal static void UnindexLockedForTests(PlacedProp p) => UnindexLocked(p);

        /// <summary>The placement packs that are moving platforms (<c>platformPacks</c>; the S0 table golden).</summary>
        internal static HashSet<uint> PlatformPacksForTests => platformPacks;

        /// <summary>The moving platforms' moving parts (<c>platformParts</c>; the S0 table golden).</summary>
        internal static HashSet<uint> PlatformPartsForTests => platformParts;

        /// <summary>The moving platforms' docks (<c>platformDocks</c>; the S0 table golden).</summary>
        internal static HashSet<uint> PlatformDocksForTests => platformDocks;
    }
}
