// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of PlayerManager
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
// SendWorldObjects takes a private nested Hold; its seam passes none (null), as a player outside a stream hold has.
namespace LandmarkEmulator.WorldServer.Game.Sessions
{
    public static partial class PlayerManager
    {
        /// <summary>The players in the world (<c>players</c>; lock-free use only from a single-threaded test).</summary>
        internal static List<Player> PlayersForTests => players;

        /// <summary>Shows <paramref name="subject"/> to <paramref name="viewer"/> (<c>Introduce</c>, as Enter does for each pair).</summary>
        internal static void IntroduceForTests(Player viewer, Player subject) => Introduce(viewer, subject);

        /// <summary>Sends a player the placed world objects in range (<c>SendWorldObjects</c> without a stream hold).</summary>
        internal static void SendWorldObjectsForTests(Player session, bool spire, bool reassertSpire) => SendWorldObjects(session, null, spire, reassertSpire);
    }
}
