// Inventory 0x2D sub 0x1A (S→C): the loot toast when loot reaches the player (rewrite Phase 4 lane L5; built by hand in
// Game/Npc/LootPinatas.Notify before, lane L3's file, which sends this model since Phase 4 wave C).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Inventory LootNotification, Inventory 0x2D sub 0x1A, S→C (0.589 reader FUN_142e78620, handler FUN_142e81590 →
    /// ClientPlayerInventoryManager::DisplayLootNotification FUN_142e7f050) [P]. Layout: <c>{string loot name, u32
    /// quality, u32 count, u32 icon}</c>: the client shows the "LootNotificationMultiple" toast
    /// (NotificationWindow:OnShowFormattedMessage) with the name in its quality's colour (the client's quality table).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.LootNotification, Direction.ToClient)]
    public sealed class InventoryLootNotification : ZoneMessage
    {
        /// <summary>The loot's name as the toast shows it (the server sends the item's name text).</summary>
        public string LootName { get; set; } = "";
        /// <summary>The item's quality (the name's colour).</summary>
        public uint Quality { get; set; }
        /// <summary>How many arrived.</summary>
        public uint Count { get; set; }
        /// <summary>The icon (an image set id).</summary>
        public uint ImageSetId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            LootName = reader.ReadString();
            Quality = reader.ReadU32();
            Count = reader.ReadU32();
            ImageSetId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.Write(LootName);
            writer.WriteU32(Quality);
            writer.WriteU32(Count);
            writer.WriteU32(ImageSetId);
        }
    }
}
