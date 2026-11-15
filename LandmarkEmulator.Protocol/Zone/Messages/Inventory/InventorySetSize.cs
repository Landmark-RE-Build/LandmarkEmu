// Inventory 0x2D sub 0x17 (S→C): a container grew (rewrite Phase 4 lane L5; written by hand in Game/Items/ItemUses before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketSetSize, Inventory 0x2D sub 0x17, S→C (0.589 reader FUN_142e81590, and the 0.695 client's) [P: 3× in
    /// play]. Layout: <c>{u32 container, u32 size}</c>; the client shows "Inventory.IncreasedSize". Sent when a storage
    /// expander grows the bag or the vault (Game/Items/ItemUses.Expand).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.SetSize, Direction.ToClient)]
    public sealed class InventorySetSize : ZoneMessage
    {
        /// <summary>The container (the bag or the vault).</summary>
        public uint Container { get; set; }
        /// <summary>Its new size.</summary>
        public uint Size { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Container = reader.ReadU32();
            Size = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Container);
            writer.WriteU32(Size);
        }
    }
}
