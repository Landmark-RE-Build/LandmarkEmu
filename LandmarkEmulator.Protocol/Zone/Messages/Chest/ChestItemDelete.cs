// ChestBase 0xFF sub 6 (S→C): an item left a chest (Phase 4 lane L3; written by hand in Game/Fixtures/Chests.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ItemDelete (ChestDeleteItem), ChestBase 0xFF sub 6 (u32), S→C [P]. Layout: <c>{u64 chest, u64 inventory, u64
    /// item}</c>. Sent to every player looking into the chest.
    /// </summary>
    [ZoneMessage(ZoneBase.Chest, ChestSub.ItemDelete, Direction.ToClient)]
    public sealed class ChestItemDelete : ZoneMessage
    {
        public ulong Chest { get; set; }
        public ulong Inventory { get; set; }
        public ulong Item { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Chest = reader.ReadU64();
            Inventory = reader.ReadU64();
            Item = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Chest);
            writer.WriteU64(Inventory);
            writer.WriteU64(Item);
        }
    }
}
