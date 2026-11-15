// Inventory 0x2D sub 0x1D (S→C): the design storage grew (rewrite Phase 4 lane L5; written by hand in Game/Items/ItemUses
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketSetVoxelStorage, Inventory 0x2D sub 0x1D, S→C (the 0.695 client's reader) [P: 7× in play]. Layout:
    /// <c>{u32 old size, u32 new size}</c> in voxels; the client shows "VoxelStorage.IncreasedSize" (Game/Items/ItemUses.Expand).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.SetVoxelStorage, Direction.ToClient)]
    public sealed class InventorySetVoxelStorage : ZoneMessage
    {
        /// <summary>The size before.</summary>
        public uint OldSize { get; set; }
        /// <summary>The size now.</summary>
        public uint NewSize { get; set; }

        public override void Read(GamePacketReader reader)
        {
            OldSize = reader.ReadU32();
            NewSize = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(OldSize);
            writer.WriteU32(NewSize);
        }
    }
}
