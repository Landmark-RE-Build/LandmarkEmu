// TradeHandler.cs: the Trade 0x3E handlers; split out of InteractionHandler in rewrite step H3a (docs/refactor-plan.md
// "Handlers"), the family's handler class with its packet models since rewrite Phase 4, lane L1b (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// TradeBase 0x3E (u8 sub): player trades (see <see cref="Game.Social.Trades"/>). The invitation subs (Initiate,
    /// InviteReply, Cancel) come on the World channel and go to the world-channel trade broker
    /// (<see cref="Game.WorldChannel.IWorldChannelService"/>); the exchange (offer, coins, accept) comes on Zone and stays
    /// with the zone, which holds the inventories. With the world-channel container running the invitation subs are
    /// answered there and never arrive here (world-channel-service.md §6.4; Game/WorldChannel/WorldChannelLink).
    /// </summary>
    [ZoneFamily(ZoneBase.Trade)]
    public static class TradeHandler
    {
        /// <summary>TradeInitiate (0x3E sub 1): invite a player (World channel).</summary>
        [ZoneMessageHandler]
        public static void Initiate(WorldSession session, TradeInitiate request)
            => Game.WorldChannel.WorldChannelServices.WorldChannel.TradeInitiate(session.Player, request);

        /// <summary>TradeInviteReply (0x3E sub 3): the invited player's answer (World channel).</summary>
        [ZoneMessageHandler]
        public static void InviteReply(WorldSession session, TradeInviteReply request)
            => Game.WorldChannel.WorldChannelServices.WorldChannel.TradeInviteReply(session.Player, request);

        /// <summary>TradeCancel (0x3E sub 7): the trade window's Cancel (World channel).</summary>
        [ZoneMessageHandler]
        public static void Cancel(WorldSession session, TradeCancel request)
            => Game.WorldChannel.WorldChannelServices.WorldChannel.TradeCancel(session.Player, request);

        /// <summary>TradeAccept (0x3E sub 6): the trade window's Accept.</summary>
        [ZoneMessageHandler]
        public static void Accept(WorldSession session, TradeAccept request) => Game.Social.Trades.Accept(session.Player, request);

        /// <summary>TradeOfferItem (0x3E sub 8): a stack into (or out of) the offer.</summary>
        [ZoneMessageHandler]
        public static void OfferItem(WorldSession session, TradeOfferItem request) => Game.Social.Trades.Offer(session.Player, request);

        /// <summary>TradeCoinCount (0x3E sub 9): the coins offered.</summary>
        [ZoneMessageHandler]
        public static void CoinCount(WorldSession session, TradeCoinCount request) => Game.Social.Trades.Coins(session.Player, request);

        /// <summary>Every other TradeBase sub: logged (the old switch's default).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.Social.Trades.Unanswered(session.Player, message);
    }
}
