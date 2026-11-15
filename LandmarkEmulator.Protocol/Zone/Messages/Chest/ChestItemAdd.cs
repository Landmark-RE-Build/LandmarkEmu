// ChestBase 0xFF sub 5 (S→C): an item came into a chest (Phase 4 lane L3; written by hand in Game/Fixtures/Chests.cs
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ItemAdd (ChestAddItem), ChestBase 0xFF sub 5 (u32), S→C [P]. Layout: <c>{u64 chest, u64 inventory, u32 length +
    /// ChestItemEntry}</c>. Sent to every player looking into the chest.
    /// </summary>
    [ZoneMessage(ZoneBase.Chest, ChestSub.ItemAdd, Direction.ToClient)]
    public sealed class ChestItemAdd : ZoneMessage
    {
        public ulong Chest { get; set; }
        public ulong Inventory { get; set; }
        public ChestItemEntry Entry { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Chest = reader.ReadU64();
            Inventory = reader.ReadU64();
            Entry = ChestItems.ReadBlock(reader).ReadRecord<ChestItemEntry>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Chest);
            writer.WriteU64(Inventory);
            ChestItems.WriteBlock(writer, w => w.WriteRecord(Entry));
        }
    }
}
