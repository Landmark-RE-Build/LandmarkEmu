namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// Player-to-player trade. TradeBase 0x3E, u8 sub (client dispatcher FUN_14358ee50; docs/protocol.md "Trade"):
    /// C→S 1 Initiate {u64 target}, 3 InviteReply {u32 trade, bool accept}, 6 Accept {u32 trade, u32 sequence, u32},
    /// 7 Cancel {u32 trade}, 8 OfferItem {u32 trade, u64 item, u32 quantity}, 9 CoinCount {u32 trade, u32 coins} (→ 10 UpdateCoinCount {u32 trade, u32 sequence, bool mine, u32 coins});
    /// S→C 2 Invite, 4 StartSession, 5 EndSession, 10 UpdateCoinCount, 11 UpdateAddItem, 12 UpdateItemCount,
    /// 13 UpdateAccept, 14 Message, 15 Rejected.
    /// Each side's offer is shown on both screens ("mine" true for the offerer). Any change clears both accepts; when
    /// both have accepted the server re-checks the offers and moves the items.
    /// <para>
    /// Two brokers for the invitation (trace/architecture/world-channel-service.md §3.3, §6.4; build step 5). The client
    /// sends Initiate / InviteReply / Cancel on the World channel and Accept / OfferItem / CoinCount on Zone.
    /// <list type="bullet">
    /// <item><b>In-process</b> (no world-channel service — the default — or while it is away and the gateway sends
    /// channel 1 here): this class handles all six subs as before (<see cref="Handle"/>); ids count up from 1.</item>
    /// <item><b>World-channel broker</b> (LandmarkEmulator.WorldChannel, TradeBroker): the service answers the World
    /// subs and drives this class with TradeZoneSessionStart → <see cref="BrokerStart"/> (the zone's checks; the trade
    /// is held, not yet open), TradeZoneSessionOpen → <see cref="BrokerOpen"/> (sent before the service's StartSession,
    /// so offers find it open) and TradeZoneSessionEnd → <see cref="BrokerEnd"/> (declined / canceled). The exchange
    /// is unchanged; whenever the zone ends a brokered trade (completed, failed, a player left, changed landscape,
    /// entered an instanced game) it sends TradeZoneSessionEnd back (<see cref="WorldChannel.WorldChannelLink.TradeEnded"/>)
    /// so the service frees the pair. Its ids start at 0x40000001 (TradeMessages.FirstBrokerTradeId), apart from ours.</item>
    /// </list>
    /// </para>
    /// </summary>
    public static partial class Trades
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// TradeMessage codes the client explains (FUN_14358ee50 case 0xE): 1 TradeCanceled, 2 ...PartnerDisconnected,
        /// 3 / 4 partner's / your offer invalid, 6 TradeCompleted, 7 TradeChangedAfterAccept, 8 "TradeCanceledYouEntered
        /// InstancedZone", 9 "...PartnerEnteredInstancedZone" (both close the window), 10 TradeCannotAcceptFullInventory.
        /// </summary>
        private const byte Canceled = 1, PartnerDisconnected = 2, PartnerOfferInvalid = 3, YourOfferInvalid = 4,
            Completed = 6, ChangedAfterAccept = 7, YouEnteredInstance = 8, PartnerEnteredInstance = 9, InventoryFull = 10;
        /// <summary>TradeZoneSessionEnd code 0 (ours, TradeMessages.EndSilently): ended without telling the players.</summary>
        private const byte Silently = 0;

        private class Side
        {
            public Player Session;
            /// <summary>Offered items: guid → quantity.</summary>
            public readonly Dictionary<ulong, uint> Items = new();
            /// <summary>Offered coins.</summary>
            public uint Coins;
            public bool Accepted;
        }

        private class Trade
        {
            public int Id;
            public Side A, B;
            public bool Started;
            /// <summary>
            /// The world-channel broker generation that started it (WorldChannelLink), 0 when the zone brokered the
            /// invitation itself. A brokered trade's end is reported back to that service.
            /// </summary>
            public int Broker;
            public int Sequence;
            public Side Of(Player s) => A.Session == s ? A : B.Session == s ? B : null;
            public Side Other(Side s) => s == A ? B : A;
        }

        /// <summary>Client text 577061 "That item was recently purchased and may not be traded yet. Please wait and try again later."</summary>
        public const uint RecentlyPurchasedText = 577061;

        private static readonly object sync = new();
        private static readonly Dictionary<int, Trade> trades = new();
        private static int nextId;

        // The client's requests (TradeBase 0x3E, read by the models in Protocol/Zone/Messages/Trade/): 1 Initiate
        // (FUN_142cb1dc0), 3 InviteReply (FUN_14358fda0 / FUN_14358ff50) and 7 Cancel (FUN_14358fef0) come on the World
        // channel (a world back end brokered the invitation: IWorldChannelService); Accept, OfferItem and CoinCount come
        // on Zone, which holds the inventories (trace/architecture/world-channel-service.md §3.3). Each runs as the old
        // switch ran it: an exception is logged at debug level and the request has no effect.

        /// <summary>TradeInitiate (sub 1).</summary>
        public static void Initiate(Player player, TradeInitiate request)
            => Run(player, TradeSub.Initiate, () => Initiate((Player)player, request.Target));

        /// <summary>TradeInviteReply (sub 3).</summary>
        public static void InviteReply(Player player, TradeInviteReply request)
            => Run(player, TradeSub.InviteReply, () => Reply((Player)player, (int)request.TradeId, request.Accept));

        /// <summary>TradeAccept (sub 6).</summary>
        public static void Accept(Player player, TradeAccept request)
            => Run(player, TradeSub.Accept, () => Accept((Player)player, (int)request.TradeId));

        /// <summary>TradeCancel (sub 7).</summary>
        public static void Cancel(Player player, TradeCancel request)
            => Run(player, TradeSub.Cancel, () => Cancel((Player)player, (int)request.TradeId));

        /// <summary>TradeOfferItem (sub 8).</summary>
        public static void Offer(Player player, TradeOfferItem request)
            => Run(player, TradeSub.OfferItem, () => Offer((Player)player, (int)request.TradeId, request.Item, request.Count));

        /// <summary>TradeCoinCount (sub 9).</summary>
        public static void Coins(Player player, TradeCoinCount request)
            => Run(player, TradeSub.CoinCount, () => Coins((Player)player, (int)request.TradeId, request.Coins));

        /// <summary>Any other TradeBase sub (the family's fallback): logged (the old switch's default).</summary>
        public static void Unanswered(Player player, SubMessage message)
            => log.Debug($"Trade packet {(byte)message.Sub} from {player.CharacterName}: {BitConverter.ToString(message.Body.ToArray())}");

        /// <summary>One request, as the old switch ran it: an exception is logged at debug level.</summary>
        private static void Run(Player player, uint sub, Action request)
        {
            try
            {
                request();
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable trade packet {sub} from {player.CharacterName}: {e.Message}");
            }
        }

        /// <summary>Initiate (Lua InitiateTradeByGuid): invite the target if both are free and on the same landscape.</summary>
        private static void Initiate(Player session, ulong target)
        {
            Player other = PlayerManager.FindByGuid(target);
            if (other == null && target != 0 && target != session.PlayerGuid)
            {
                // Gone (logged out or another world): the client's own "[player] is not online at this." (L175).
                TargetNotOnline.Tell(session, target);
                log.Info($"{session.CharacterName} can't trade with 0x{target:X}: not online here.");
                return;
            }
            if (Social.SocialServices.IgnoreCache.Refuses(other, session))
                return;
            lock (sync)
            {
                if (other == null || other == session || other.ZoneId != session.ZoneId
                    || trades.Values.Any(t => t.A.Session == session || t.B.Session == session
                        || t.A.Session == other || t.B.Session == other))
                {
                    log.Info($"{session.CharacterName} can't trade with 0x{target:X} now.");
                    return;
                }
                var trade = new Trade { Id = ++nextId, A = new Side { Session = session }, B = new Side { Session = other } };
                trades[trade.Id] = trade;
                other.Send(new TradeInvite { Inviter = Identity(session), TradeId = (uint)trade.Id });
                log.Info($"{session.CharacterName} invited {other.CharacterName} to trade ({trade.Id}).");
            }
        }

        private static void Reply(Player session, int id, bool accept)
        {
            Trade trade;
            lock (sync)
            {
                if (!trades.TryGetValue(id, out trade) || trade.B.Session != session || trade.Started)
                    return;
                if (!accept)
                    trades.Remove(id);
                else
                    trade.Started = true;
            }
            if (!accept)
            {
                trade.A.Session.Send(new TradeRejected { Decliner = Identity(session) });
                Reported(trade, Silently);
                return;
            }
            foreach ((Side me, Side other) in new[] { (trade.A, trade.B), (trade.B, trade.A) })
                me.Session.Send(new TradeStartSession { Partner = other.Session.PlayerGuid, PartnerName = Identity(other.Session), TradeId = (uint)id });
            log.Info($"Trade {id} started: {trade.A.Session.CharacterName} ↔ {trade.B.Session.CharacterName}.");
        }

        /// <summary>OfferItem: set how many of a bag item this side offers (0 takes it back).</summary>
        private static void Offer(Player session, int id, ulong itemGuid, uint quantity)
        {
            Trade trade; Side me;
            lock (sync)
            {
                if (!Active(session, id, out trade, out me))
                    return;
                CharacterItemModel item = session.Inventory.Get(itemGuid);
                // NO_TRADE items (Lumens, site flags, store expansions, titles...) stay with their owner.
                if (item == null || item.Container != Inventory.Inventory.BagContainer || Chests.HasItems(itemGuid)
                    || Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId) is { NoTrade: true })
                    return;
                // A store purchase still in its waiting period (audit-wiki-gaps #7): the client's own line 577061 "That
                // item was recently purchased and may not be traded yet. Please wait and try again later." [P text; I: no
                // trade packet carries it, so it goes as a system message].
                if (Inventory.Inventory.IsTradeLocked(item))
                {
                    SystemMessages.Show(session, RecentlyPurchasedText);
                    return;
                }
                quantity = Math.Min(quantity, item.Count);
                bool known = me.Items.ContainsKey(itemGuid);
                if (quantity == 0)
                    me.Items.Remove(itemGuid);
                else
                    me.Items[itemGuid] = quantity;
                Changed(trade);
                int seq = trade.Sequence;
                foreach (Side viewer in new[] { me, trade.Other(me) })
                {
                    bool mine = viewer == me;
                    if (known || quantity == 0)
                        viewer.Session.Send(new TradeUpdateItemCount
                        {
                            TradeId = (uint)id, Sequence = (uint)seq, Mine = mine, Item = itemGuid, Count = quantity, Unknown0 = false
                        });
                    else
                    {
                        var record = Inventory.Inventory.ToPacket(item);
                        record.Count = quantity;
                        viewer.Session.Send(new TradeUpdateAddItem
                        {
                            TradeId = (uint)id, Sequence = (uint)seq, Mine = mine, Item = record, Unknown0 = false
                        });
                    }
                }
            }
        }

        /// <summary>
        /// May Lumens change hands (setting LumenTrading, off = live: "Lumens ... cannot be traded", Landmark Wipe Q&amp;A,
        /// 14 Mar 2016)? The coins of the trade window are Lumens (<see cref="Player.Coins"/>, item 1579).
        /// </summary>
        internal static bool LumenTradingAllowed
            => WorldConfig.Current?.LumenTrading ?? false;

        /// <summary>CoinCount: the coins a side offers (at most its balance, none while Lumens may not be traded); shown on
        /// both screens.</summary>
        private static void Coins(Player session, int id, uint coins)
        {
            Trade trade; Side me; int seq;
            lock (sync)
            {
                if (!Active(session, id, out trade, out me))
                    return;
                // Lumens are no-trade on live (LumenTrading off): an offer of them is invalid and stays at nothing.
                if (coins > session.Coins || (coins > 0 && !LumenTradingAllowed))
                {
                    session.Send(new TradeMessage { Code = YourOfferInvalid });
                    coins = me.Coins;   // keep (and re-show) the previous offer
                }
                else if (coins != me.Coins)
                {
                    me.Coins = coins;
                    Changed(trade);
                }
                seq = trade.Sequence;
            }
            foreach (Side viewer in new[] { me, trade.Other(me) })
                viewer.Session.Send(new TradeUpdateCoinCount { TradeId = (uint)id, Sequence = (uint)seq, Mine = viewer == me, Coins = coins });
        }

        private static void Accept(Player session, int id)
        {
            Trade trade; Side me; bool both;
            lock (sync)
            {
                if (!Active(session, id, out trade, out me))
                    return;
                me.Accepted = true;
                both = trade.Other(me).Accepted;
            }
            session.Send(new TradeUpdateAccept { TradeId = (uint)id, Partner = false });
            trade.Other(me).Session.Send(new TradeUpdateAccept { TradeId = (uint)id, Partner = true });
            if (both)
                Complete(trade);
        }

        /// <summary>Both accepted: check the offers still exist and fit, then swap them.</summary>
        private static void Complete(Trade trade)
        {
            lock (sync)
                trades.Remove(trade.Id);
            foreach (Side side in new[] { trade.A, trade.B })
            {
                // Offer's rules again, not only "still there": an offered stack can change after it was offered without
                // the trade hearing of it — a store purchase in its waiting period merged into it (Inventory.MoveCount locks
                // the joined stack) would otherwise be handed over all the same.
                bool valid = side.Coins <= side.Session.Coins && (side.Coins == 0 || LumenTradingAllowed) && side.Items.All(o => side.Session.Inventory.Get(o.Key) is { } i
                    && i.Container == Inventory.Inventory.BagContainer && i.Count >= o.Value
                    && !Inventory.Inventory.IsTradeLocked(i) && !Chests.HasItems(i.Id));
                if (!valid)
                {
                    side.Session.Send(new TradeMessage { Code = YourOfferInvalid });
                    trade.Other(side).Session.Send(new TradeMessage { Code = PartnerOfferInvalid });
                    End(trade, YourOfferInvalid);
                    log.Info($"Trade {trade.Id} failed: {side.Session.CharacterName}'s offer is no longer there.");
                    return;
                }
                Side receiver = trade.Other(side);
                var incoming = side.Items.Select(o => (side.Session.Inventory.Get(o.Key).ItemDefinitionId, o.Value)).ToList();
                if (!receiver.Session.Inventory.CanReceive(incoming, receiver.Items))
                {
                    receiver.Session.Send(new TradeMessage { Code = InventoryFull });
                    side.Session.Send(new TradeMessage { Code = Canceled });
                    End(trade, InventoryFull);
                    log.Info($"Trade {trade.Id} failed: {receiver.Session.CharacterName}'s bag has no room.");
                    return;
                }
            }
            // Take both offers first, then give, so neither side's incoming items fill the slots of its outgoing ones.
            // Each item keeps its instance state (wear: a worn sword arrives as worn, audit-wiki-gaps #1).
            var moving = new List<(Player To, uint Definition, uint Count, Inventory.ItemState State)>();
            var designs = new List<(Player To, ulong OldItem)>();
            foreach (Side side in new[] { trade.A, trade.B })
                foreach ((ulong guid, uint count) in side.Items)
                {
                    CharacterItemModel offered = side.Session.Inventory.Get(guid);
                    uint definition = offered.ItemDefinitionId;
                    Inventory.ItemState state = Inventory.Inventory.StateOf(offered);
                    side.Session.TakeFromStack(guid, count);
                    if (definition == DesignItems.PlayerDesignItem)
                        designs.Add((trade.Other(side).Session, guid));
                    else
                        moving.Add((trade.Other(side).Session, definition, count, state));
                }
            foreach ((Player to, uint definition, uint count, Inventory.ItemState state) in moving)
                to.GiveItem(definition, count, state);
            // A Player Design item is one design each: a new single item, with the design moved onto it.
            foreach ((Player to, ulong oldItem) in designs)
                if (to.Inventory.AddSingle(DesignItems.PlayerDesignItem) is { } single)
                {
                    to.SendItem(single, replace: false);
                    DesignItems.Moved(oldItem, single.Id);
                }
            if (designs.Count > 0)
                foreach (Side side in new[] { trade.A, trade.B })
                    Achievements.DesignTraded(side.Session);
            foreach (Side side in new[] { trade.A, trade.B })
                if (side.Coins > 0 && side.Session.ChangeCoins(-side.Coins))
                    trade.Other(side).Session.ChangeCoins(side.Coins);
            foreach (Side side in new[] { trade.A, trade.B })
            {
                side.Session.Send(new TradeMessage { Code = Completed });
                if (trade.A.Items.Count + trade.B.Items.Count > 0)
                    Achievements.Traded(side.Session);
            }
            End(trade, Completed);
            log.Info($"Trade {trade.Id} completed: {trade.A.Session.CharacterName} gave {trade.A.Items.Count} stack(s), "
                + $"{trade.B.Session.CharacterName} gave {trade.B.Items.Count} (coins {trade.A.Coins} / {trade.B.Coins}).");
        }

        private static void Cancel(Player session, int id)
        {
            Trade trade;
            lock (sync)
            {
                if (!trades.TryGetValue(id, out trade) || trade.Of(session) == null)
                    return;
                trades.Remove(id);
            }
            foreach (Side side in new[] { trade.A, trade.B })
                side.Session.Send(new TradeMessage { Code = Canceled });
            End(trade, Canceled);
        }

        /// <summary>A player left: their partner is told and the trade ends.</summary>
        public static void Forget(Player session)
        {
            List<Trade> gone;
            lock (sync)
            {
                gone = trades.Values.Where(t => t.Of(session) != null).ToList();
                foreach (Trade t in gone)
                    trades.Remove(t.Id);
            }
            foreach (Trade trade in gone)
            {
                Player other = trade.Other(trade.Of(session)).Session;
                other.Send(new TradeMessage { Code = PartnerDisconnected });
                other.Send(new TradeEndSession { TradeId = (uint)trade.Id });
                Reported(trade, PartnerDisconnected);
            }
        }

        /// <summary>
        /// A trader moved away from the trade: to another landscape (both see TradeCanceled) or into a running instanced
        /// game (codes 8 / 9, "...you / your partner entered an instanced zone"). Trades need both on one landscape.
        /// </summary>
        public static void Moved(Player session, bool intoGame)
        {
            List<Trade> gone;
            lock (sync)
            {
                gone = trades.Values.Where(t => t.Of(session) != null).ToList();
                foreach (Trade t in gone)
                    trades.Remove(t.Id);
            }
            foreach (Trade trade in gone)
            {
                Player other = trade.Other(trade.Of(session)).Session;
                session.Send(new TradeMessage { Code = intoGame ? YouEnteredInstance : Canceled });
                other.Send(new TradeMessage { Code = intoGame ? PartnerEnteredInstance : Canceled });
                End(trade, intoGame ? YouEnteredInstance : Canceled);
                log.Info($"Trade {trade.Id} canceled: {session.CharacterName} {(intoGame ? "entered a game" : "changed landscape")}.");
            }
        }

        /// <summary>
        /// EndSession 0x3E/5 to both; a brokered trade's end goes back to its world channel with <paramref name="code"/>
        /// (the TradeMessage code the players were shown).
        /// </summary>
        private static void End(Trade trade, byte code)
        {
            foreach (Side side in new[] { trade.A, trade.B })
                side.Session.Send(new TradeEndSession { TradeId = (uint)trade.Id });
            Reported(trade, code);
        }

        /// <summary>
        /// The zone ended (or refused) a trade a world channel brokered: TradeZoneSessionEnd to it, so it frees the
        /// pair (world-channel-service.md §6.4 step 5). Nothing for the zone's own trades.
        /// </summary>
        private static void Reported(Trade trade, byte code)
        {
            if (trade.Broker != 0)
                WorldChannel.WorldChannelLink.TradeEnded(trade.Broker, trade.Id, code);
        }

        // ---- the world-channel trade broker (world-channel-service.md §6.4; WorldChannelLink, world thread) --------------

        /// <summary>
        /// TradeZoneSessionStart (spec §6.4 step 1): the world channel's trade <paramref name="id"/> between the inviter
        /// <paramref name="characterA"/> and <paramref name="characterB"/>. The same checks as <see cref="Initiate"/> —
        /// B is not ignoring A, both online on one landscape, neither in a trade (ours or brokered) — then the trade is
        /// held (not open: offers are refused until <see cref="BrokerOpen"/>). Returns the two sessions for the
        /// TradeZoneSessionReady reply (the service then sends TradeInvite to B), or (null, null) when refused (the
        /// in-process Initiate only logged that too; the client is told nothing).
        /// </summary>
        public static (Player A, Player B) BrokerStart(int broker, int id, ulong characterA, ulong characterB)
        {
            Player session = PlayerManager.FindByGuid(characterA);
            Player other = PlayerManager.FindByGuid(characterB);
            if (session == null || Social.SocialServices.IgnoreCache.Refuses(other, session))
                return (null, null);
            lock (sync)
            {
                if (id <= 0 || trades.ContainsKey(id) || other == null || other == session || other.ZoneId != session.ZoneId
                    || trades.Values.Any(t => t.A.Session == session || t.B.Session == session
                        || t.A.Session == other || t.B.Session == other))
                {
                    log.Info($"{session.CharacterName} can't trade with 0x{characterB:X} now (world channel trade {id}).");
                    return (null, null);
                }
                trades[id] = new Trade { Id = id, Broker = broker, A = new Side { Session = session }, B = new Side { Session = other } };
            }
            log.Info($"{session.CharacterName} invited {other.CharacterName} to trade ({id}, through the world channel).");
            return (session, other);
        }

        /// <summary>
        /// TradeZoneSessionOpen (spec §6.4 step 2): B accepted; the exchange is open. The world channel sends
        /// StartSession 0x3E/4 to both right after (the in-process <see cref="Reply"/> sends it itself).
        /// </summary>
        public static void BrokerOpen(int broker, int id)
        {
            Trade trade;
            lock (sync)
            {
                if (!trades.TryGetValue(id, out trade) || trade.Broker != broker || trade.Started)
                    return;
                trade.Started = true;
            }
            log.Info($"Trade {id} started: {trade.A.Session.CharacterName} ↔ {trade.B.Session.CharacterName} (world channel).");
        }

        /// <summary>
        /// TradeZoneSessionEnd from the world channel: code 0 = the invitation was declined (the inviter already got
        /// TradeRejected from the service): forgotten quietly, as the in-process <see cref="Reply"/> does; any other
        /// code (1 TradeCanceled from TradeCancel, spec §6.4 step 4): TradeMessage code and EndSession to both, as the
        /// in-process <see cref="Cancel"/> does. Not reported back (the service ended it).
        /// </summary>
        public static void BrokerEnd(int broker, int id, byte code)
        {
            Trade trade;
            lock (sync)
            {
                if (!trades.TryGetValue(id, out trade) || trade.Broker != broker)
                    return;
                trades.Remove(id);
            }
            if (code == Silently)
                return;
            foreach (Side side in new[] { trade.A, trade.B })
            {
                side.Session.Send(new TradeMessage { Code = code });
                side.Session.Send(new TradeEndSession { TradeId = (uint)trade.Id });
            }
            log.Info($"Trade {id} ended by the world channel (code {code}).");
        }

        /// <summary>
        /// The world channel of <paramref name="broker"/> is gone (its link closed): every trade it brokered ends with
        /// TradeCanceled for both (spec §7 — "the zone keeps a TradeZoneSession only while WC confirms it"); a
        /// restarted service starts with an empty table.
        /// </summary>
        public static void BrokerLost(int broker)
        {
            List<Trade> gone;
            lock (sync)
            {
                gone = trades.Values.Where(t => t.Broker == broker).ToList();
                foreach (Trade t in gone)
                    trades.Remove(t.Id);
            }
            foreach (Trade trade in gone)
                foreach (Side side in new[] { trade.A, trade.B })
                {
                    side.Session.Send(new TradeMessage { Code = Canceled });
                    side.Session.Send(new TradeEndSession { TradeId = (uint)trade.Id });
                }
            if (gone.Count > 0)
                log.Warn($"World channel gone: {gone.Count} brokered trade(s) canceled.");
        }

        /// <summary>A change to an offer: bump the sequence and clear accepts (telling both sides if one had accepted).</summary>
        private static void Changed(Trade trade)
        {
            trade.Sequence++;
            if (trade.A.Accepted || trade.B.Accepted)
            {
                trade.A.Accepted = trade.B.Accepted = false;
                foreach (Side side in new[] { trade.A, trade.B })
                    side.Session.Send(new TradeMessage { Code = ChangedAfterAccept });
            }
        }

        private static bool Active(Player session, int id, out Trade trade, out Side me)
        {
            me = null;
            if (!trades.TryGetValue(id, out trade) || !trade.Started)
                return false;
            me = trade.Of(session);
            return me != null;
        }

        /// <summary>Character identity as the client reads it (FUN_142b8c3c0): u32 ×3 (0), first name, last name ("").</summary>
        private static NameBlock Identity(Player s) => new() { First = s.CharacterName };
    }
}
