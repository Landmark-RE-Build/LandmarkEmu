// ClaimsSetAdvetureModeHandler.cs: the Claims 0xF9 sub 0x43 SetAdvetureMode handler, the one Claims sub the Games lane
// owns (rewrite Phase 5 wave D, lane L6, docs/packets/recipe.md "Wave D"; until then a case of the Claims switch,
// Game/Sites/Claims.cs HandleRequest). The rest of the family is in Sites/ClaimsHandler.cs.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>ClaimsBase 0xF9 sub 0x43: a build site's Play / Edit mode (<see cref="Game.Sites.Claims.SetAdventureStatus"/>).</summary>
    public static class ClaimsSetAdvetureModeHandler
    {
        /// <summary>
        /// SetAdvetureMode (0x43, F5 / the Play Mode button): the owner, or a builder with full access, switches the site
        /// between Play and Edit mode; the story tools start or stop (a short body is ignored).
        /// </summary>
        [ZoneMessageHandler]
        public static void SetAdvetureMode(WorldSession session, ClaimsSetAdvetureMode request)
        {
            if (!request.Truncated)
                Game.Sites.Claims.SetAdventureStatus(session.Player, request.Claim, request.Status);
        }
    }
}
