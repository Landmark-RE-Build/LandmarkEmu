// PlayerTitleHandler.cs: the PlayerTitle 0x94 handlers (rewrite Phase 4 lane L4, the per-family recipe in
// docs/packets/recipe.md; split out of InteractionHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// PlayerTitleBase 0x94 (u8 sub): titles (<see cref="Game.Progression.Titles"/>). The family class: the client's
    /// other subs go to <see cref="Other"/> and, as before, get no answer and no log line beyond the dispatcher's.
    /// </summary>
    [ZoneFamily(ZoneBase.PlayerTitle)]
    public static class PlayerTitleHandler
    {
        /// <summary>RequestSelect (sub 4): the title to show; a body too short for the id is ignored, as before.</summary>
        [ZoneMessageHandler]
        public static void RequestSelect(WorldSession session, PlayerTitleRequestSelect request)
        {
            if (!request.Truncated)
                Game.Progression.Titles.Select(session.Player, request.TitleId);
        }

        /// <summary>Every other sub: ignored (the old handler returned for any sub but RequestSelect).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
        }
    }
}
