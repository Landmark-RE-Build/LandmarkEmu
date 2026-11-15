// ItemTransfers.cs: moving items (rewrite step H3b; docs/refactor-plan.md "Handlers"): TransferItem's bag moves, swaps,
// splits and the hotbar tool switch, equipping and unequipping (right-click, and from code: build mode, emotes).
// Moved verbatim from Network/Handlers/InventoryHandler, which calls it and answers the client.

namespace LandmarkEmulator.WorldServer.Game.Inventory
{
    /// <summary>Moving items between bag, vault and equipment slots: see <see cref="Transfer"/>, <see cref="Equip"/>.</summary>
    public static class ItemTransfers
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Puts an item into an equipment slot (EquipmentSlotDefinitions id); what was there swaps to the bag. Also from code
        /// (build mode bringing the held item back).
        /// </summary>
        public static void Equip(Player session, ulong itemGuid, uint equipSlotId)
        {
            CharacterItemModel item = session.Inventory.Get(itemGuid);
            // A vault item is worn only while the vault is open within reach (as TransferItem): right-click Equip names
            // the item by guid alone, which reached the vault from anywhere.
            if (item == null || (item.Container == Game.Inventory.Inventory.VaultContainer && !Game.Items.Vaults.CanAccess(session)))
                return;
            uint? slot = Game.Inventory.Inventory.EquippedSlotFor(equipSlotId);
            if (slot == null)
                return;
            var equipmentBefore = session.VisibleEquipment();
            List<CharacterItemModel> moved = session.Inventory.MoveTo(item, Game.Inventory.Inventory.EquippedContainer, slot.Value);
            if (moved.Count == 0)
                log.Debug($"Equip of {item.ItemDefinitionId} into equipment slot {equipSlotId} refused.");
            foreach (CharacterItemModel changed in moved)
                session.SendItem(changed, replace: true);
            session.SendEquipmentChanges(equipmentBefore);
        }

        /// <summary>Takes whatever is in an equipment slot back to the bag (also from code: build mode putting the held item away).</summary>
        public static void Unequip(Player session, uint equipSlotId)
        {
            uint? slot = Game.Inventory.Inventory.EquippedSlotFor(equipSlotId);
            CharacterItemModel item = slot == null ? null : session.Inventory.At(Game.Inventory.Inventory.EquippedContainer, slot.Value);
            if (item == null)
                return;
            var equipmentBefore = session.VisibleEquipment();
            List<CharacterItemModel> moved = session.Inventory.MoveTo(item, Game.Inventory.Inventory.BagContainer, TransferItemRequest.AnySlot);
            foreach (CharacterItemModel changed in moved)
                session.SendItem(changed, replace: true);
            session.SendEquipmentChanges(equipmentBefore);
        }

        private static bool IsStorage(uint container)
            => container == Game.Inventory.Inventory.BagContainer || container == Game.Inventory.Inventory.VaultContainer;

        private static bool IsMatchingStack(Game.Inventory.Inventory inventory, CharacterItemModel item, ItemLocation destination)
            => destination.Slot != TransferItemRequest.AnySlot && inventory.At(destination.Container, destination.Slot) is { } target
               && target != item && target.ItemDefinitionId == item.ItemDefinitionId;

        /// <summary>
        /// TransferItem: the first location is the destination, the second the source. Handles bag moves and swaps, the
        /// hotbar tool switch (one request meaning "wield this, put the held tool away"), deselecting the held tool, and
        /// right-click equip/unequip (where the client names slots that don't fit; see <see cref="Game.Inventory.Inventory.MoveTo"/>).
        /// Returns whether anything moved.
        /// </summary>
        public static bool Transfer(Player session, TransferItemRequest request)
        {
            Game.Inventory.Inventory inventory = session.Inventory;
            inventory.LastRefusal = 0;
            // The vault only while one is open within reach (Game.Items.Vaults).
            if ((request.Source.Container == Game.Inventory.Inventory.VaultContainer
                 || request.Destination.Container == Game.Inventory.Inventory.VaultContainer) && !Game.Items.Vaults.CanAccess(session))
            {
                log.Debug($"{session.CharacterName}: vault transfer refused (no vault open within reach).");
                return false;
            }
            // A concrete source slot names the item to move. The guid can be a different item: switching tools sends
            // "main hand → bag" carrying the guid of the tool about to be wielded. The guid only identifies the item
            // when the source slot is "any".
            CharacterItemModel item = request.Source.Slot != TransferItemRequest.AnySlot
                ? inventory.At(request.Source.Container, request.Source.Slot) ?? inventory.Get(request.ItemGuid)
                : inventory.Get(request.ItemGuid);
            if (item == null)
                return false;
            CharacterItemModel wanted = inventory.Get(request.ItemGuid);
            // The same vault rule for the items themselves: a request naming an empty bag slot (or a worn slot, for the
            // tool switch) finds its item by guid, so "bag slot → bag" carrying a vault item's guid took it out of the vault
            // from anywhere, and the hotbar tool switch could wield a tool stored in the vault.
            if ((item.Container == Game.Inventory.Inventory.VaultContainer || wanted?.Container == Game.Inventory.Inventory.VaultContainer)
                && !Game.Items.Vaults.CanAccess(session))
            {
                log.Debug($"{session.CharacterName}: transfer of a vault item refused (no vault open within reach).");
                return false;
            }

            var equipmentBefore = session.VisibleEquipment();
            bool sameSpot = request.Source.Container == request.Destination.Container
                && request.Source.Slot == request.Destination.Slot;
            List<CharacterItemModel> moved;
            ItemLocation? equipSlot = request.Destination.Container == Game.Inventory.Inventory.EquippedContainer ? request.Destination
                : request.Source.Container == Game.Inventory.Inventory.EquippedContainer ? request.Source
                : null;
            if (!sameSpot && wanted != null && equipSlot != null)
            {
                // Action bar use of a tool. The guid is the tool the player picked; one location is its equipment
                // slot. The tool is wielded and whatever was held swaps into the bag (switching sends one request:
                // held slot → bag, guid = new tool). Picking the tool already held keeps it held, matching the
                // client, which keeps that slot selected.
                bool held = wanted.Container == Game.Inventory.Inventory.EquippedContainer && wanted.Slot == equipSlot.Value.Slot;
                bool toBag = request.Destination.Container != Game.Inventory.Inventory.EquippedContainer;
                // Esc (put the tool away) sends "held slot → bag" naming the held tool twice. By the second the hand is
                // already empty: it's the repeat, not a switch to that tool (handled as one, the tool came straight back).
                if (toBag && !held && inventory.At(Game.Inventory.Inventory.EquippedContainer, equipSlot.Value.Slot) == null)
                    return true;
                if (held && toBag)
                    // Deselecting the hotbar slot of the held tool: "held slot → bag" naming that same tool.
                    moved = inventory.MoveTo(wanted, request.Destination.Container, request.Destination.Slot);
                else
                {
                    moved = held ? new() : inventory.MoveTo(wanted, Game.Inventory.Inventory.EquippedContainer, equipSlot.Value.Slot);
                    if (held)
                        return true;
                }
            }
            else if (!sameSpot && request.Quantity > 0 && IsStorage(request.Source.Container) && IsStorage(request.Destination.Container)
                && (request.Quantity < item.Count || IsMatchingStack(inventory, item, request.Destination)))
            {
                // Part of a stack (split dialog / Ctrl-drag), or a stack dropped onto the same item: split or merge.
                var counted = inventory.MoveCount(item, request.Destination.Container, request.Destination.Slot, request.Quantity);
                foreach ((CharacterItemModel changed, bool deleted) in counted)
                    if (deleted)
                        session.Send(new ClientUpdateItemDelete { Guid = changed.Id });
                    else
                        session.SendItem(changed, replace: true);
                return counted.Count > 0;
            }
            else
                moved = sameSpot
                    ? inventory.ToggleEquip(item)
                    : inventory.MoveTo(item, request.Destination.Container, request.Destination.Slot);
            if (moved.Count == 0)
                log.Debug($"Transfer of {item.ItemDefinitionId} to {request.Destination.Container}/{request.Destination.Slot} refused.");

            foreach (CharacterItemModel changed in moved)
                session.SendItem(changed, replace: true);
            session.SendEquipmentChanges(equipmentBefore);
            // A right-clicked tool also goes on the action bar (loading tip 351, still in the 0.695 Tips.txt: "Right-
            // Clicking a tool in your Inventory will send it directly to your hotbar for use.").
            if (moved.Count > 0 && IsRightClickEquip(request) && wanted?.Container == Game.Inventory.Inventory.EquippedContainer)
                session.PlaceOnActionBar(wanted);
            return moved.Count > 0;
        }

        /// <summary>
        /// The TransferItem a right-click on a bag item sends when the item is a main-hand item (definition +0x34 = 2:
        /// pick, axe, extractor, the other gathering tools, weapons) or matches the active tool (+0x16c): Lua
        /// ClientInventory.ActivateItem (ItemContainerBase.as:303-316, button 1) → FUN_1435dd400 → FUN_143457220 →
        /// FUN_142f24db0(inventory, guid, in bag, -1) = destination {equipped, any slot}, source {bag, any slot}, the
        /// guid, quantity -1, no swap [P]. The hotbar's own tool use (FUN_14345af10 → FUN_14345afe0) and an armour
        /// right-click name the main-hand slot and swap instead, a drag names both slots: none of them is this.
        /// In 0.589 the same branch put the item on the action bar on the client (FUN_1433aa0c0 → FUN_1433a0b80);
        /// 0.695 replaced that call with this equip, so the action bar slot is the server's part (<see
        /// cref="Player.PlaceOnActionBar"/>) [I: live's reply is not captured; the tip and the 0.589 client say what
        /// the player saw].
        /// </summary>
        internal static bool IsRightClickEquip(TransferItemRequest request)
            => request.Destination.Container == Game.Inventory.Inventory.EquippedContainer
               && request.Destination.Slot == TransferItemRequest.AnySlot
               && request.Source.Container == Game.Inventory.Inventory.BagContainer
               && request.Source.Slot == TransferItemRequest.AnySlot
               && !request.Swap;
    }
}
