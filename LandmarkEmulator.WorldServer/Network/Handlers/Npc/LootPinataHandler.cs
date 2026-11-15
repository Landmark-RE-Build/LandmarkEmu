// LootPinataHandler.cs: the LootPinata 0xFB handlers: the subs with a model bound by their models, the rest through
// the family's fallback (Phase 4 lane L3; split out of InteractionHandler in rewrite step H3a, docs/refactor-plan.md
// "Handlers").

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>LootPinataBase 0xFB (u8 sub): mined chunks. The family class: the subs without a model go to
    /// <see cref="Other"/>.</summary>
    [ZoneFamily(ZoneBase.LootPinata)]
    public static class LootPinataHandler
    {
        /// <summary>PickupLoot (5): a pinata reached its owner; a body too short for the loot id is ignored, as before.</summary>
        [ZoneMessageHandler]
        public static void PickupLoot(WorldSession session, LootPinataPickupLoot m)
        {
            if (!m.Truncated)
                Game.Npc.LootPinatas.Pickup(session.Player, m.LootId);
        }

        /// <summary>RequestClaimOwnerlessLoot (7): a claim of an ownerless pinata; a body too short for the loot id is
        /// ignored, as before.</summary>
        [ZoneMessageHandler]
        public static void RequestClaimOwnerlessLoot(WorldSession session, LootPinataRequestClaimOwnerlessLoot m)
        {
            if (!m.Truncated)
                Game.Npc.LootPinatas.ClaimOwnerless(session.Player, m.LootId);
        }

        /// <summary>
        /// LootPinataBase 0xFB, every other sub: ignored, as the old switch and the retired legacy LootPinataRequest
        /// handler ignored them (see <see cref="Game.Npc.LootPinatas"/>).
        /// </summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
        }
    }
}
