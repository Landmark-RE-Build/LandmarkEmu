// InventoryHandler.cs: the InventoryBase 0x2D request handlers, one per sub (rewrite Phase 4 lane L5; before, one
// HandleInventory read the legacy SubRequest16 body by hand, in the flat Network/Handlers/InventoryHandler.cs).
namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Inventory requests (InventoryBase 0x2D, u16 sub): moving items (drag, hotbar tool switch, right-click equip and
    /// unequip), deleting, sorting, the overflow, using items, tooltips. Item changes go back as ItemUpdate; equipment
    /// changes are broadcast. Every other sub is counted unanswered ("Inventory").
    /// </summary>
    [ZoneFamily(ZoneBase.Inventory)]
    public static class InventoryHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// TransferItem (0x16), always answered by TransferItemResponse (0x19): the request echoed as it came, then the
        /// result; the client waits for it before it sends the second half of a tool switch.
        /// </summary>
        [ZoneMessageHandler]
        public static void RequestTransferItem(WorldSession session, InventoryRequestTransferItem request)
        {
            byte[] body = request.Source.ToArray();
            log.Debug($"TransferItem from {session.Player.CharacterName}: {BitConverter.ToString(body)}");
            uint result = Game.Inventory.InventoryRequests.Transfer(session.Player, request.Request);
            session.Player.Send(new InventoryTransferItemResponse { Request = body, Result = result });
        }

        [ZoneMessageHandler]
        public static void ItemInstanceTooltipRequest(WorldSession session, InventoryItemInstanceTooltipRequest request)
            => Game.Inventory.ItemTooltips.Answer(session.Player, request);

        [ZoneMessageHandler]
        public static void ItemInstanceFullTooltipRequest(WorldSession session, InventoryItemInstanceFullTooltipRequest request)
            => Game.Inventory.ItemTooltips.Answer(session.Player, request);

        [ZoneMessageHandler]
        public static void ItemDefinitionTooltipRequest(WorldSession session, InventoryItemDefinitionTooltipRequest request)
            => Game.Inventory.ItemTooltips.Answer(session.Player, request);

        [ZoneMessageHandler]
        public static void RequestOverflowAbsorb(WorldSession session, InventoryRequestOverflowAbsorb request)
            => Game.Inventory.InventoryRequests.AbsorbOverflow(session.Player);

        /// <summary>RequestDeleteItem (client FUN_142e85xxx): u64 item guid, u32 count, u32 mode.</summary>
        [ZoneMessageHandler]
        public static void RequestDeleteItem(WorldSession session, InventoryRequestDeleteItem request)
        {
            if (!request.Truncated)
                Game.Inventory.InventoryRequests.Delete(session.Player, request.Guid, request.Count);
        }

        [ZoneMessageHandler]
        public static void ToggleAutoResupply(WorldSession session, InventoryToggleAutoResupply request)
        {
            if (!request.Truncated)
                Game.Inventory.InventoryRequests.ToggleAutoResupply(session.Player, request.Guid, request.On != 0);
        }

        /// <summary>The bag's "sort by" (ClientInventory.SetItemsToSlots): u32 container, u32 n, n × {u32 slot, u64 guid}.</summary>
        [ZoneMessageHandler]
        public static void RearrangeItemSlots(WorldSession session, InventoryRearrangeItemSlots request)
        {
            if (!request.Truncated)
                Game.Inventory.InventoryRequests.Rearrange(session.Player, request.Container,
                    request.Entries.Select(e => (e.Slot, e.Guid)).ToList());
        }

        /// <summary>Right-click "Equip" (Lua EquipItem → FUN_14331fc60): u64 item guid, u32 profile, u32 equip slot.</summary>
        [ZoneMessageHandler]
        public static void EquipByGuid(WorldSession session, InventoryEquipByGuid request)
        {
            if (!request.Truncated)
                Game.Inventory.ItemTransfers.Equip(session.Player, request.Guid, request.EquipSlot);
        }

        /// <summary>Unequip (the same Lua call with no item): u32 equip slot, u32 profile.</summary>
        [ZoneMessageHandler]
        public static void EquippedRemove(WorldSession session, InventoryEquippedRemove request)
        {
            if (!request.Truncated)
                Game.Inventory.ItemTransfers.Unequip(session.Player, request.EquipSlot);
        }

        [ZoneMessageHandler]
        public static void ActivateItem(WorldSession session, InventoryActivateItem request)
        {
            if (!request.Truncated)
                Game.Inventory.InventoryRequests.Activate(session.Player, request.Guid);
        }

        /// <summary>
        /// InventoryPacketEquipByItemRecord {List&lt;ItemRecord&gt;} (FUN_142fcbbb0): no shipped UI calls it. Logged until
        /// decisions 6.59 / 6.60 settle the store (L137; then: equip each listed record the player owns via ItemTransfers.Equip).
        /// </summary>
        [ZoneMessageHandler]
        public static void EquipByItemRecord(WorldSession session, InventoryEquipByItemRecord request)
            => log.Info($"{session.Player.CharacterName}: EquipByItemRecord ({request.Tail.Length} bytes) not handled (store pending).");

        /// <summary>Every other sub: counted unanswered.</summary>
        [ZoneSubFallback]
        public static void Unknown(WorldSession session, SubMessage message)
        {
            Network.OpcodeStats.Unanswered("Inventory", message.Sub);
            log.Debug($"Unhandled inventory request 0x{message.Sub:X2} ({message.Body.Length} bytes).");
        }
    }
}
