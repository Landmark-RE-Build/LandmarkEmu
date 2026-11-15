// InventoryRequests.cs: what the server does with the Inventory 0x2D requests that have no other system: moves, deleting,
// sorting, the overflow, auto-resupply, using an item (rewrite Phase 4 lane L5: the statements moved, unchanged, out of
// the flat InventoryHandler, which now only routes each typed request here).
namespace LandmarkEmulator.WorldServer.Game.Inventory
{
    /// <summary>The Inventory family's request rules, each taking the player and the request's typed values.</summary>
    public static class InventoryRequests
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// TransferItem (0x16): a chest move (owner type 3 on either side) goes to the chest, everything else to the
        /// inventory. Returns the TransferItemResponse result: done, a refusal with its own client message (0x22 unique-equip
        /// dialog, TASKS 6.54), else the generic one.
        /// </summary>
        public static uint Transfer(Player player, TransferItemRequest transfer)
            => transfer.Source.OwnerType == Fixtures.Chests.ChestOwnerType || transfer.Destination.OwnerType == Fixtures.Chests.ChestOwnerType
                ? Fixtures.Chests.Transfer(player, transfer)
                : ItemTransfers.Transfer(player, transfer) ? Fixtures.Chests.TransferDone
                : player.Inventory.LastRefusal != 0 ? player.Inventory.LastRefusal : Fixtures.Chests.TransferFailedInInventory;

        /// <summary>RequestOverflowAbsorb (0x1C): the overflow's items into the bag where they fit.</summary>
        public static void AbsorbOverflow(Player player)
        {
            var moved = player.Inventory.AbsorbOverflow();
            foreach ((var item, bool deleted, bool added) in moved)
                if (deleted)
                    player.Send(new ClientUpdateItemDelete { Guid = item.Id });
                else
                    player.SendItem(item, replace: !added);
            if (player.Inventory.HasOverflow)
                Social.Chat.System(player, "Your bag is full; some items are still in overflow.");
            log.Info($"{player.CharacterName} retrieved overflow: {moved.Count} stacks changed.");
        }

        /// <summary>RequestDeleteItem (0x0B): destroys <paramref name="count"/> of the stack.</summary>
        public static void Delete(Player player, ulong guid, uint count)
        {
            var equipmentBefore = player.VisibleEquipment();
            if (player.TakeFromStack(guid, count) is { } taken)
            {
                // A destroyed chest that still held items: its contents go with it (they were keyed to its
                // guid, which nothing holds any more, and stayed in the chest table and in memory for good).
                if (player.Inventory.Get(guid) == null && Fixtures.Chests.HasItems(guid))
                    Fixtures.Chests.Empty(guid, null);
                player.SendEquipmentChanges(equipmentBefore);
                log.Info($"{player.CharacterName} destroyed {count} × item {taken.ItemDefinitionId}.");
            }
        }

        /// <summary>RearrangeItemSlots (0x0E): the bag's (or the vault's) "sort by".</summary>
        public static void Rearrange(Player player, uint container, List<(uint, ulong)> order)
        {
            uint capacity = container == Inventory.BagContainer ? player.Inventory.BagSize
                : container == Items.ItemUses.VaultContainer ? Items.ItemUses.VaultSizeOf(player.PlayerGuid) : 0;
            var changed = player.Inventory.Rearrange(container, order, capacity);
            foreach (CharacterItemModel item in changed)
                player.SendItem(item, replace: true);
            log.Info($"{player.CharacterName} sorted container {container}: {order.Count} listed, {changed.Count} moved.");
        }

        /// <summary>
        /// InventoryPacketToggleAutoResupply (Inventory 0x2D sub 0x0D) {u64 item guid, bool on} [P: writer FUN_142f18aa0
        /// writes the u16 family and sub (FUN_142f169d0), the guid (FUN_142c128f0) and one byte]. Sent by the client's
        /// CoinStoreScreen.TurnOnAutoResupply / TurnOffAutoResupply Lua natives (FUN_1435eeb90 / FUN_1435eec10 →
        /// FUN_142f261b0) with an item definition id: the client takes the first stack of that definition (its
        /// definition map, keyed at ClientItem +0x178 by FUN_142ced2c0 from +0x8), returns at once when the definition
        /// fails its check FUN_142f1d360 (<see cref="ItemDefinitionManager.ItemDefinition.AutoResupplyAllowed"/>)
        /// and sends only a change, after setting its own +0xdc [P]. No shipped UI or script calls either native (0.589
        /// and 0.695 AS3, Resources/Scripts) and no live definition passes the check, so a stock client never sends it;
        /// the switch is still kept as live kept it (items.auto_resupply). Nothing on the client acts on +0xdc beyond
        /// keeping it (readers: the item record readers / writers / copies and the uncalled getter FUN_142f21ff0) [P];
        /// what live's server did with it (PS2's auto-resupply re-bought a consumable at the depot) is not known yet
        /// (OPEN-LEADS). No reply: the client expects none.
        /// </summary>
        public static void ToggleAutoResupply(Player player, ulong itemGuid, bool on)
        {
            CharacterItemModel item = player.Inventory.Get(itemGuid);
            // The client's own check (FUN_142f1d360) on the item's definition: a toggle it would never send is refused.
            if (item == null || ItemDefinitionManager.Get(item.ItemDefinitionId) is not { AutoResupplyAllowed: true })
            {
                log.Debug($"{player.CharacterName}: auto-resupply {(on ? "on" : "off")} for item 0x{itemGuid:X} refused (no such item or not allowed).");
                return;
            }
            if (player.Inventory.SetAutoResupply(item, on))
                log.Info($"{player.CharacterName}: auto-resupply {(on ? "on" : "off")} for item {item.ItemDefinitionId} (0x{itemGuid:X}).");
        }

        /// <summary>Using an item from the inventory: prop items start placing their prop.</summary>
        public static void Activate(Player player, ulong itemGuid)
        {
            CharacterItemModel item = player.Inventory.Get(itemGuid);
            if (item == null)
                return;
            if (Production.RecipeBook.Learn(player, item.ItemDefinitionId))
                return;
            if (Items.ItemUses.TryActivate(player, item) || Progression.Titles.TryUseItem(player, item) || Sites.SiteContents.TryUse(player, item)
                || Construction.DesignItems.TryUse(player, item))
                return;
            uint propId = ItemDefinitionManager.Get(item.ItemDefinitionId)?.PropId ?? 0;
            // A prop item starts its placement; build mode opens for it (PLACE_OPENS_BUILD_MODE, Game/Construction/BuildModeHolster).
            if (propId != 0)
                Construction.BuildModeHolster.OpenForPlacement(player, Fixtures.Props.BeginPlacement(player, propId, item.ItemDefinitionId, item.Id));
            else
                log.Debug($"{player.CharacterName} activated item {item.ItemDefinitionId}, which has no use yet.");
        }
    }
}
