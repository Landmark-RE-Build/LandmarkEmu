// ChestHandler.cs: the Chest 0xFF handlers: the subs with a model bound by their models, the rest through the family's
// fallback (Phase 4 lane L3; split out of InteractionHandler in rewrite step H3a, docs/refactor-plan.md "Handlers").

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>ChestBase 0xFF (u32 sub): chests. The family class: the subs without a model go to <see cref="Other"/>.</summary>
    [ZoneFamily(ZoneBase.Chest)]
    public static class ChestHandler
    {
        /// <summary>StopObservingChest (2): the chest window closed.</summary>
        [ZoneMessageHandler]
        public static void StopObservingChest(WorldSession session, ChestStopObservingChest m)
            => Game.Fixtures.Chests.StopObserving(session.Player);

        /// <summary>InventoryListRequest (3): the chest's contents; a body too short for the chest guid is only logged.</summary>
        [ZoneMessageHandler]
        public static void InventoryListRequest(WorldSession session, ChestInventoryListRequest m)
        {
            // A body too short for the guid is logged as a sub without a model is (the sub and the bytes it had).
            if (m.Truncated)
                Game.Fixtures.Chests.Handle(session.Player, new SubMessage
                {
                    Family = ZoneBase.Chest, Sub = ChestSub.InventoryListRequest, WireSub = ChestSub.InventoryListRequest, Body = m.Tail
                });
            else
                Game.Fixtures.Chests.SendContents(session.Player, m.Chest);
        }

        /// <summary>
        /// ChestBase 0xFF, every other sub (the client sends none): logged at debug level with its body, as the retired
        /// legacy ChestRequest handler did (see <see cref="Game.Fixtures.Chests"/>).
        /// </summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.Fixtures.Chests.Handle(session.Player, message);
    }
}
