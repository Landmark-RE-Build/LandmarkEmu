namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    /// <summary>
    /// Storage chests: placed chest props hold items. Protocol (ChestBase 0xFF, u32 sub after the opcode; client
    /// dispatcher FUN_142dad120, see docs/protocol.md "Chests"; the layouts are the models'):
    /// - clicking a chest (Command InteractRequest) → server <see cref="ChestEnableWindow"/> (1) → the client records the
    ///   chest and asks <see cref="ChestInventoryListRequest"/> (3) → server <see cref="ChestInventoryListResponse"/>
    ///   (4), which opens the chest window (Lua DisplayChestWindow);
    /// - items are moved with InventoryBase TransferItem; chest locations have owner type 3 and the chest as owner;
    /// - the server then sends <see cref="ChestItemAdd"/> (5) / <see cref="ChestItemDelete"/> (6) to every player looking
    ///   into that chest, until they send <see cref="ChestStopObservingChest"/> (2).
    /// The chest's inventory guid (which keys the client's chest view) is the chest prop's guid.
    /// </summary>
    public static partial class Chests
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>At most 50 chests per build site (update notes, 21 March 2016).</summary>
        public const int MaxPerSite = 50;

        /// <summary>Owner type of an item location inside a chest (TransferItem; the client's item OwnerType).</summary>
        public const uint ChestOwnerType = 3;
        /// <summary>"Open the Simple Medium Chest prop by clicking on it" (Props To You).</summary>
        private const uint OpenChestObjective = 740;
        /// <summary>PropDefs id of the Simple Medium Chest.</summary>
        private const uint SimpleMediumChest = 2113;

        private static readonly object sync = new();
        /// <summary>Chest guid → its items.</summary>
        private static readonly Dictionary<ulong, List<ChestItemModel>> contents = new();
        /// <summary>Who has which chest open (for live updates).</summary>
        private static readonly Dictionary<Player, ulong> watching = new();
        /// <summary>Chest prop ids → slots (built from PropDefs).</summary>
        private static Dictionary<uint, uint> chestProps;

        /// <summary>Loads every chest's contents (server start).</summary>
        public static void Load()
        {
            List<ChestItemModel> stored = Db.World.GetChestItems();
            lock (sync)
                foreach (ChestItemModel item in stored)
                    Of(item.ChestGuid).Add(item);
            log.Info($"Loaded {stored.Count} chest item(s) in {contents.Count} chest(s).");
        }

        private static List<ChestItemModel> Of(ulong chest)
        {
            if (!contents.TryGetValue(chest, out var list))
                contents[chest] = list = new List<ChestItemModel>();
            return list;
        }

        /// <summary>
        /// Player storage chests: the craftable props named "Chest …" or "… Treasure Chest" (PropDefs with a prop recipe).
        /// The client sizes the window from the server's ListResponse; sizes follow its Chests.txt steps (10-35): small
        /// 10, large 30, the rest 20.
        /// </summary>
        public static uint Slots(uint propId)
        {
            if (chestProps == null)
            {
                var found = new Dictionary<uint, uint>();
                foreach (var def in GameTables.PropDefs.Entries)
                {
                    if (def.PropRecipeId == 0)
                        continue;
                    string name = TextManager.Instance.GetTextForId(def.NameStringId) ?? "";
                    if (!name.Contains("Chest", StringComparison.OrdinalIgnoreCase))
                        continue;
                    found[def.Id] = name.Contains("Small", StringComparison.OrdinalIgnoreCase) ? 10u
                        : name.Contains("Large", StringComparison.OrdinalIgnoreCase) ? 30u : 20u;
                }
                chestProps = found;
                log.Info($"{found.Count} chest props.");
            }
            return chestProps.TryGetValue(propId, out uint slots) ? slots : 0;
        }

        public static bool IsChest(ulong guid) => Props.Find(guid) is { } prop && Slots(prop.PropId) > 0;

        /// <summary>Can this player use the chest: its owner, or anyone the build site under it lets plunder.</summary>
        private static bool MayUse(Player session, Props.PlacedProp prop)
        {
            if (prop.OwnerGuid == session.PlayerGuid)
                return true;
            var p = TerrainEdits.ToGlobal(new System.Numerics.Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y,
                prop.Spawn.Position.Z));
            return Claims.IsInsideAny(prop.Zone, p.X, p.Y, p.Z)
                && Claims.Allows(session.PlayerGuid, p.X, p.Y, p.Z, Claims.PermissionPlunder, prop.Zone);
        }

        /// <summary>A click on a chest (Command InteractRequest): EnableWindow makes the client ask for the contents.</summary>
        public static void Interact(Player session, ulong chest)
            => session.Send(new ChestEnableWindow { Chest = chest });

        /// <summary>StopObservingChest (2) from the client: the chest window closed, no more live updates.</summary>
        public static void StopObserving(Player player)
        {
            lock (sync)
                watching.Remove(player);
        }

        /// <summary>
        /// A ChestBase packet the server does not act on (a sub without a model, through the family's fallback, or an
        /// InventoryListRequest too short for its chest guid): logged at debug level with its sub and body.
        /// </summary>
        public static void Handle(Player session, SubMessage message)
            => log.Debug($"Chest packet {message.Sub} from {session.CharacterName}: {BitConverter.ToString(message.Body.ToArray())}");

        /// <summary>
        /// InventoryListRequest (3) from the client: answers with <see cref="ChestInventoryListResponse"/> (4), which opens
        /// the window when the player may use the chest, and watches the chest for them.
        /// </summary>
        public static void SendContents(Player player, ulong chest)
        {
            Props.PlacedProp prop = Props.Find(chest);
            uint slots = prop == null ? 0 : Slots(prop.PropId);
            bool allowed = slots > 0 && prop.Zone == player.ZoneId && MayUse(player, prop);
            List<ChestItemModel> items;
            lock (sync)
            {
                items = allowed ? Of(chest).ToList() : new();
                if (allowed)
                    watching[player] = chest;
            }
            player.Send(new ChestInventoryListResponse
            {
                Result = allowed ? ChestInventoryListResponse.Opened : ChestInventoryListResponse.AccessDenied,
                Owner = prop?.OwnerGuid ?? 0ul,
                Chest = chest,
                Inventory = chest,                              // inventory guid
                TitleTextId = prop?.Spawn.NameId ?? 0u,         // window title
                Slots = slots,
                Items = items.Select(item => new ChestItemEntry { Item = ToPacket(item) }).ToList(),
            });
            if (allowed && prop.PropId == SimpleMediumChest)
                Achievements.Progress(player, OpenChestObjective);
            log.Info($"{player.CharacterName} opened chest 0x{chest:X} ({items.Count}/{slots}){(allowed ? "" : ": refused")}.");
        }

        /// <summary>A chest item as the client's item record: owner type 3, the chest as inventory and chest owner.</summary>
        private static InventoryItem ToPacket(ChestItemModel item)
        {
            var packet = new InventoryItem
            {
                Guid = item.Id,
                Count = item.Count,
                ContainerId = 0,
                SlotId = item.Slot,
                OwnerType = ChestOwnerType,
                InventoryId = item.ChestGuid,
                ChestOwnerGuid = item.ChestGuid,
                ChestSlot = item.Slot,
                Wear = BitConverter.SingleToUInt32Bits(item.Wear),   // its condition, as in the bag
                AutoResupply = item.AutoResupply && Inventory.Inventory.AutoResupplyKept,   // ClientItem +0xdc, as in the bag
                SecondsSinceLastCast = int.MaxValue
            };
            Inventory.Inventory.FillDefinition(packet, item.ItemDefinitionId);
            // A stored Player Design item still names its design (the bag's record block, DesignItems.ItemBlock).
            if (item.ItemDefinitionId == DesignItems.PlayerDesignItem)
                packet.Design = DesignItems.ItemBlock(item.Id);
            return packet;
        }

        /// <summary>
        /// Hands <paramref name="count"/> of a chest item to a player's bag (or overflow) as the same item: with its wear
        /// (audit-wiki-gaps #1). A Player Design item comes out as a new single item and its design moves onto it
        /// (<see cref="DesignItems.Moved"/>, as a trade does; audit-wiki-gaps #3: before, the design stayed keyed to the
        /// chest item's guid and the item came out empty). False when a Player Design item finds no free bag slot.
        /// </summary>
        private static bool GiveOut(Player to, ChestItemModel item, uint count, bool toOverflow)
        {
            var state = new Inventory.ItemState(item.Wear, AutoResupply: item.AutoResupply);
            if (item.ItemDefinitionId == DesignItems.PlayerDesignItem)
            {
                CharacterItemModel single = toOverflow
                    ? to.Inventory.AddToOverflow(DesignItems.PlayerDesignItem, 1, state).Select(c => c.Item).FirstOrDefault()
                    : to.Inventory.AddSingle(DesignItems.PlayerDesignItem);
                if (single == null)
                    return false;
                DesignItems.Moved(item.Id, single.Id);
                to.SendItem(single, replace: false);   // after the move: the record names the design it holds
                return true;
            }
            if (toOverflow)
                foreach ((CharacterItemModel changed, bool isNew) in to.Inventory.AddToOverflow(item.ItemDefinitionId, count, state))
                    to.SendItem(changed, replace: !isNew);
            else
                to.GiveItem(item.ItemDefinitionId, count, state);
            return true;
        }

        /// <summary>
        /// TransferItem touching a chest (either location with owner type 3). Bag → chest moves (part of) a stack into a
        /// free chest slot; chest → bag puts it back in the bag (stacking as usual); chest → chest moves it to an
        /// empty slot. Returns whether anything moved.
        /// </summary>
        /// <summary>
        /// TransferItemResponse results (client names, FUN_143b966c0 / 0.695 FUN_143c53a90). The client explains 0x16 /
        /// 0x17, 0x20, 0x21, 0x12 and 0x25 with its own chest texts (0.589 FUN_142e81590, 0.695 FUN_142f202e0 case 0x19):
        /// 0x21 "Can't take NO_TRADE item if you're not original owner of item" → 561999
        /// Chest.ChestAccessCantTakeNoTradeItemIfNotOwner.
        /// </summary>
        public const uint TransferDone = 0x1, DestinationFull = 0x2, SourceNotFound = 0x3, FraudTimer = 0x12, TransferFailedInInventory = 0x13,
            NoSourceChestPermission = 0x16, NoDestinationChestPermission = 0x17, NoTradeIntoClaimChest = 0x20,
            NoTradeNotOriginalOwner = 0x21, ChestWithItemsIntoChest = 0x25;

        public static uint Transfer(Player session, TransferItemRequest request)
        {
            bool toChest = request.Destination.OwnerType == ChestOwnerType;
            bool fromChest = request.Source.OwnerType == ChestOwnerType;
            ulong chest = toChest ? request.Destination.OwnerGuid : request.Source.OwnerGuid;
            Props.PlacedProp prop = Props.Find(chest);
            uint slots = prop == null ? 0 : Slots(prop.PropId);
            if (slots == 0 || prop.Zone != session.ZoneId || !MayUse(session, prop))
            {
                log.Info($"{session.CharacterName}: chest transfer refused (chest 0x{chest:X}, slots {slots}).");
                return slots == 0 || prop.Zone != session.ZoneId ? SourceNotFound : toChest ? NoDestinationChestPermission : NoSourceChestPermission;
            }

            if (toChest && !fromChest)
                return Deposit(session, chest, slots, request);
            if (fromChest && !toChest)
                return Withdraw(session, chest, prop, request);
            return MoveWithin(session, chest, slots, request);
        }

        private static uint Deposit(Player session, ulong chest, uint slots, TransferItemRequest request)
        {
            CharacterItemModel item = session.Inventory.Get(request.ItemGuid);
            // Vault items only while the vault is open within reach (InventoryHandler's rule): the item is found by guid,
            // so a chest window was a way into the vault from anywhere.
            if (item == null || item.Container == Inventory.Inventory.EquippedContainer
                || (item.Container == Inventory.Inventory.VaultContainer && !Vaults.CanAccess(session)))
                return SourceNotFound;
            if (HasItems(item.Id))
                return ChestWithItemsIntoChest;
            // A store purchase in its waiting period: 0x12 "Item can't be traded if it has fraud timer on it", shown as
            // 562759 Chest.AccessDeniedFraudTimer "Recent purchases can't be placed into chests right away. Please wait and
            // try again later." (0.695 FUN_142f202e0 case 0x19; audit-wiki-gaps #7).
            if (Inventory.Inventory.IsTradeLocked(item))
                return FraudTimer;
            // "Can't place NO_TRADE item into claim's chest if you're not claim owner" (client reason 0x20).
            if (Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId) is { NoTrade: true }
                && Props.Find(chest) is Props.PlacedProp placed && !OwnsSiteOf(session, placed))
                return NoTradeIntoClaimChest;
            uint count = request.Quantity == 0 ? item.Count : Math.Min(request.Quantity, item.Count);
            // A Player Design item's design is keyed by its guid: it goes in whole and keeps the guid (one per stack anyway).
            if (item.ItemDefinitionId == DesignItems.PlayerDesignItem)
                count = item.Count;
            ChestItemModel stored;
            lock (sync)
            {
                List<ChestItemModel> list = Of(chest);
                uint? slot = request.Destination.Slot < slots && list.All(i => i.Slot != request.Destination.Slot)
                    ? request.Destination.Slot
                    : Enumerable.Range(0, (int)slots).Select(s => (uint?)s).FirstOrDefault(s => list.All(i => i.Slot != s));
                if (slot == null)
                    return DestinationFull;
                stored = new ChestItemModel
                {
                    // The whole stack keeps its guid; a split part gets a new one.
                    Id = count == item.Count ? item.Id : Inventory.Inventory.NewItemGuid(),
                    ChestGuid = chest,
                    ItemDefinitionId = item.ItemDefinitionId,
                    Count = count,
                    Slot = slot.Value,
                    // The item keeps its wear in the chest and comes back with it (audit-wiki-gaps #1).
                    Wear = item.Wear,
                    // Its auto-resupply switch stays with it too (Inventory 0x2D sub 0x0D).
                    AutoResupply = item.AutoResupply,
                    // Who it belonged to: a non-tradeable item comes out only for them (Withdraw, audit-wiki-gaps #2).
                    DepositorGuid = session.PlayerGuid
                };
                list.Add(stored);
            }
            session.TakeFromStack(item.Id, count);
            ChestItemModel copy = stored;
            Db.World.Save(c => c.ChestItem.Add(copy))
                .ContinueWith(t => log.Error(t.Exception, "Failed to save chest item."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            BroadcastAdd(chest, stored);
            return TransferDone;
        }

        /// <summary>Does the player own the build site the chest stands on (or is it on no site)?</summary>
        private static bool OwnsSiteOf(Player session, Props.PlacedProp chest)
        {
            var at = new System.Numerics.Vector3(chest.Spawn.Position.X, chest.Spawn.Position.Y, chest.Spawn.Position.Z);
            return Claims.ClaimAt(chest.Zone, at) is not ulong site || Claims.OwnerOf(site) == session.PlayerGuid;
        }

        /// <summary>
        /// May <paramref name="taker"/> take this chest item? A tradeable one always; a non-tradeable one only its depositor,
        /// or the chest's owner when the row has no depositor (rows from before it was kept).
        /// </summary>
        internal static bool MayWithdraw(bool noTrade, ulong depositor, ulong chestOwner, ulong taker)
            => !noTrade || (depositor != 0 ? depositor : chestOwner) == taker;

        /// <summary>
        /// Chest → bag. A non-tradeable item (NO_TRADE: Lumen-bought, founder and soulbound items) comes out only for the
        /// player who put it in — rows from before the depositor was kept count as the chest owner's — else result 0x21,
        /// which the client shows as 561999 "Can't take non-tradeable items that didn't originally belong to you."
        /// (audit-wiki-gaps #2; without it any visitor with Pillage and Plunder took a site owner's no-trade items).
        /// </summary>
        private static uint Withdraw(Player session, ulong chest, Props.PlacedProp prop, TransferItemRequest request)
        {
            ChestItemModel item;
            lock (sync)
                item = Of(chest).FirstOrDefault(i => i.Id == request.ItemGuid)
                    ?? Of(chest).FirstOrDefault(i => i.Slot == request.Source.Slot);
            if (item == null)
                return SourceNotFound;
            if (!MayWithdraw(Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId) is { NoTrade: true }, item.DepositorGuid,
                prop.OwnerGuid, session.PlayerGuid))
            {
                log.Info($"{session.CharacterName}: may not take no-trade item {item.ItemDefinitionId} from chest 0x{chest:X} (depositor 0x{item.DepositorGuid:X}).");
                return NoTradeNotOriginalOwner;
            }
            uint count = request.Quantity == 0 ? item.Count : Math.Min(request.Quantity, item.Count);
            if (!GiveOut(session, item, count, toOverflow: false))
                return DestinationFull;
            bool gone;
            lock (sync)
            {
                item.Count -= count;
                gone = item.Count == 0;
                if (gone)
                    Of(chest).Remove(item);
            }
            ulong id = item.Id;
            uint left = item.Count;
            Db.World.Save(c =>
            {
                var model = new ChestItemModel { Id = id };
                c.ChestItem.Attach(model);
                if (gone)
                    c.ChestItem.Remove(model);
                else
                    model.Count = left;
            }).ContinueWith(t => log.Error(t.Exception, "Failed to save chest item."),
                System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            BroadcastDelete(chest, id);
            if (!gone)
                BroadcastAdd(chest, item);
            return TransferDone;
        }

        private static uint MoveWithin(Player session, ulong chest, uint slots, TransferItemRequest request)
        {
            ChestItemModel item;
            lock (sync)
            {
                List<ChestItemModel> list = Of(chest);
                item = list.FirstOrDefault(i => i.Id == request.ItemGuid);
                if (item == null)
                    return SourceNotFound;
                if (request.Destination.Slot >= slots || list.Any(i => i.Slot == request.Destination.Slot))
                    return TransferFailedInInventory;
                item.Slot = request.Destination.Slot;
            }
            ulong id = item.Id;
            uint slot = item.Slot;
            Db.World.SaveFields(new ChestItemModel { Id = id },
                model => model.Slot = slot, nameof(ChestItemModel.Slot));
            BroadcastDelete(chest, id);
            BroadcastAdd(chest, item);
            return TransferDone;
        }

        /// <summary><see cref="ChestItemAdd"/> (5) to everyone looking into the chest (the chest is its inventory guid).</summary>
        private static void BroadcastAdd(ulong chest, ChestItemModel item)
            => Watchers(chest).SendToAll(new ChestItemAdd { Chest = chest, Inventory = chest, Entry = new ChestItemEntry { Item = ToPacket(item) } });

        /// <summary><see cref="ChestItemDelete"/> (6) to everyone looking into the chest.</summary>
        private static void BroadcastDelete(ulong chest, ulong itemGuid)
            => Watchers(chest).SendToAll(new ChestItemDelete { Chest = chest, Inventory = chest, Item = itemGuid });

        private static List<Player> Watchers(ulong chest)
        {
            lock (sync)
                return watching.Where(w => w.Value == chest && !w.Key.Disconnected).Select(w => w.Key).ToList();
        }

        /// <summary>Dev/testing: puts items straight into a chest's first free slot.</summary>
        public static void DevPut(ulong chest, uint definitionId, uint count)
        {
            Props.PlacedProp prop = Props.Find(chest);
            uint slots = prop == null ? 0 : Slots(prop.PropId);
            ChestItemModel item;
            lock (sync)
            {
                List<ChestItemModel> list = Of(chest);
                uint? slot = Enumerable.Range(0, (int)slots).Select(s => (uint?)s).FirstOrDefault(s => list.All(i => i.Slot != s));
                if (slot == null)
                    return;
                item = new ChestItemModel { Id = Inventory.Inventory.NewItemGuid(), ChestGuid = chest, ItemDefinitionId = definitionId, Count = count, Slot = slot.Value };
                list.Add(item);
            }
            Db.World.Save(c => c.ChestItem.Add(item));
            BroadcastAdd(chest, item);
        }

        /// <summary>
        /// Moves a chest's contents to another key: from a placed chest to the bag item it was picked up as, or back to
        /// the chest placed from that item (the live game keeps a picked-up chest's items inside it).
        /// </summary>
        public static void Move(ulong from, ulong to)
        {
            List<ChestItemModel> items;
            lock (sync)
            {
                if (!contents.Remove(from, out items))
                    return;
                foreach (ChestItemModel item in items)
                    item.ChestGuid = to;
                contents[to] = items;
                foreach (var w in watching.Where(w => w.Value == from).Select(w => w.Key).ToList())
                    watching.Remove(w);
            }
            List<ulong> ids = items.Select(i => i.Id).ToList();
            Db.World.Save(c =>
            {
                foreach (ulong id in ids)
                {
                    var model = new ChestItemModel { Id = id };
                    c.ChestItem.Attach(model);
                    model.ChestGuid = to;
                    c.MarkModified(model, nameof(model.ChestGuid));
                }
            }).ContinueWith(t => log.Error(t.Exception, "Failed to move chest contents."),
                System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            log.Info($"Chest contents ({items.Count} stack(s)) moved from 0x{from:X} to 0x{to:X}.");
        }

        /// <summary>
        /// Does a chest hold this player's item of a definition: a chest they placed, one on a build site they own (the
        /// only chests a NO_TRADE item can be put into, <see cref="Deposit"/>), or a picked-up chest in their bag? For
        /// "restore missing items" checks
        /// (<see cref="Entitlements.RestoreFounderItems"/>).
        /// </summary>
        public static bool HoldsFor(Player session, uint definitionId)
        {
            List<ulong> chests;
            lock (sync)
                chests = contents.Where(c => c.Value.Any(i => i.ItemDefinitionId == definitionId && i.Count > 0)).Select(c => c.Key).ToList();
            foreach (ulong chest in chests)
                if (session.Inventory.Get(chest) != null)
                    return true;   // a picked-up chest in their bag keeps its contents under its item guid (Move)
                else if (Props.Find(chest) is Props.PlacedProp placed
                    && (placed.OwnerGuid == session.PlayerGuid
                        || Claims.ClaimAt(placed.Zone, new System.Numerics.Vector3(placed.Spawn.Position.X, placed.Spawn.Position.Y,
                            placed.Spawn.Position.Z)) is ulong site && Claims.OwnerOf(site) == session.PlayerGuid))
                    return true;
            return false;
        }

        public static bool HasItems(ulong chest)
        {
            lock (sync)
                return contents.TryGetValue(chest, out var list) && list.Count > 0;
        }

        /// <summary>
        /// A chest prop is leaving the world (picked up, or its build site deleted): its contents go to
        /// <paramref name="to"/>'s bag, or are dropped when nobody takes them.
        /// </summary>
        public static void Empty(ulong chest, Player to)
        {
            List<ChestItemModel> items;
            lock (sync)
            {
                if (!contents.Remove(chest, out items))
                    return;
                foreach (var w in watching.Where(w => w.Value == chest).Select(w => w.Key).ToList())
                    watching.Remove(w);
            }
            if (to != null)
                foreach (ChestItemModel item in items)
                    GiveOut(to, item, item.Count, toOverflow: false);
            Db.World.Save(c => c.ChestItem.RemoveRange(c.ChestItem.Where(i => i.ChestGuid == chest)))
                .ContinueWith(t => log.Error(t.Exception, "Failed to empty chest."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            log.Info($"Chest 0x{chest:X} emptied ({items.Count} stack(s)){(to != null ? $" into {to.CharacterName}'s bag" : "")}.");
        }

        /// <summary>
        /// A lapsed site's chest comes back through Build Site Contents: its items go to the owner's overflow tab (wiki
        /// Chests: the chest and its items go to the overflow inventory).
        /// Returns how many stacks moved.
        /// </summary>
        public static int EmptyToOverflow(ulong chest, Player owner)
        {
            List<ChestItemModel> items;
            lock (sync)
            {
                if (!contents.Remove(chest, out items))
                    return 0;
                foreach (var w in watching.Where(w => w.Value == chest).Select(w => w.Key).ToList())
                    watching.Remove(w);
            }
            foreach (ChestItemModel item in items)
                GiveOut(owner, item, item.Count, toOverflow: true);
            Db.World.Save(c => c.ChestItem.RemoveRange(c.ChestItem.Where(i => i.ChestGuid == chest)))
                .ContinueWith(t => log.Error(t.Exception, "Failed to empty chest."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            log.Info($"Chest 0x{chest:X}: {items.Count} stack(s) moved to {owner.CharacterName}'s overflow.");
            return items.Count;
        }

        public static void Forget(Player session)
        {
            lock (sync)
                watching.Remove(session);
        }

        /// <summary>
        /// The kind of an item in a chest, for its tooltip (InventoryHandler: ItemInstanceTooltipRequest with owner type 3,
        /// Lua ClientInventory.RequestDetailsForItemInChest): only for the chest the player has open; null otherwise.
        /// </summary>
        public static uint? ItemKindFor(Player session, ulong chest, ulong item)
        {
            lock (sync)
                return watching.TryGetValue(session, out ulong open) && open == chest && contents.TryGetValue(chest, out var list)
                    && list.FirstOrDefault(i => i.Id == item) is { } stored ? stored.ItemDefinitionId : null;
        }
    }
}
