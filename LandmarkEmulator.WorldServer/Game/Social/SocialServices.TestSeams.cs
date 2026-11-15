// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of SocialServices
// that the packet-family tests replace (rewrite step W0.7: the Ignore pilot checks what reaches the social service). The
// test assembly sees internal members (InternalsVisibleTo in the project file).
//
// Why they exist: tests used to reach this state by reflection, with the member name as a string. The server rework
// moves and renames such members, and a string lookup then fails only when the test runs. With these accessors the
// tests name the member at compile time: a step that moves the field re-points the accessor (one line here), or the
// tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them.
namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class SocialServices
    {
        /// <summary>The social service the zone hands requests to (<c>Service</c>; private setter).</summary>
        internal static ISocialService ServiceForTests { get => Service; set => Service = value; }
    }
}
