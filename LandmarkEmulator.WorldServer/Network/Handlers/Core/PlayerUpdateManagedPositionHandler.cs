// PlayerUpdateManagedPositionHandler.cs: the PlayerUpdateManagedPosition 0xC7 handler; split out of MiscHandler
// unchanged (rewrite step H3a, docs/refactor-plan.md "Handlers"); on its new-form model since Phase 4 lane L12
// (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>PlayerUpdateManagedPosition 0xC7: positions of client-driven entities.</summary>
    public static class PlayerUpdateManagedPositionHandler
    {
        /// <summary>Positions of client-driven entities (a held prop); not relayed, others see the saved prop.</summary>
        [ZoneMessageHandler]
        public static void HandleManagedPosition(WorldSession session, PlayerUpdateManagedPosition update)
        {
        }
    }
}
