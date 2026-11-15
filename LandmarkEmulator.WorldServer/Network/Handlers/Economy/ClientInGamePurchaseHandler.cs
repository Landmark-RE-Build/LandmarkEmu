// ClientInGamePurchaseHandler.cs: the ClientInGamePurchase 0xD0 handler (rewrite Phase 4 lane L8, the per-family recipe
// in docs/packets/recipe.md; split out of InteractionHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>ClientInGamePurchase 0xD0: a store bundle bought with in-game currency.</summary>
    public static class ClientInGamePurchaseHandler
    {
        /// <summary>
        /// PacketClientInGamePurchase 0xD0 (Lua InGamePurchaseStoreScreen.PurchaseBundleWithInGameCurrency): a bundle of the
        /// client's store bought with in-game currency — Lumens here, through the Showcase store's purchase (see
        /// <see cref="Game.Economy.StoreBundles.HandlePurchase"/>). Zone channel, in both commerce modes (the Lumens are this world's).
        /// </summary>
        [ZoneMessageHandler]
        public static void Purchase(WorldSession session, ClientInGamePurchase request)
            => Game.Economy.StoreBundles.HandlePurchase(session.Player, request.First, request.Second, request.Third);
    }
}
