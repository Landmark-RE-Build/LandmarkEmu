// CorrectNpcHeightsHandler.cs: the CorrectNpcHeights 0x114 handler (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; split out of MiscHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>CorrectNpcHeights 0x114: the client's NPC height corrections.</summary>
    public static class CorrectNpcHeightsHandler
    {
        /// <summary>The client's NPC height corrections (0x114): see Creatures.CorrectHeights.</summary>
        [ZoneMessageHandler]
        public static void CorrectHeights(WorldSession session, CorrectNpcHeights heights)
            => Game.Npc.Creatures.CorrectHeights(session.Player, heights.Guids, heights.Heights);
    }
}
