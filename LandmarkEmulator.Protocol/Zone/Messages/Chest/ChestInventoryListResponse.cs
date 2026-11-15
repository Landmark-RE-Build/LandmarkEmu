// ChestBase 0xFF sub 4 (S→C): a chest's contents, which opens its window (Phase 4 lane L3; written by hand in
// Game/Fixtures/Chests.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryListResponse, ChestBase 0xFF sub 4 (u32), S→C (reader 0.589 FUN_142da90f0) [P]. Layout: <c>{u32 result,
    /// u64 owner, u64 chest, u64 inventory, u32 title text id, u32 slots, bool unsolicited, u32 length + {u32 n ×
    /// ChestItemEntry}}</c>.
    /// <list type="bullet">
    ///   <item><see cref="Result"/>: <see cref="Opened"/> opens the window (Lua DisplayChestWindow);
    ///     <see cref="AccessDenied"/> shows Chest.ClaimAccessDenied.</item>
    ///   <item><see cref="Owner"/>: the chest's owner (0 for a chest that is not placed).</item>
    ///   <item><see cref="Inventory"/>: the inventory guid that keys the client's chest view; the server sends the chest
    ///     prop's guid.</item>
    ///   <item><see cref="TitleTextId"/>: the window title (the chest prop's name).</item>
    ///   <item><see cref="Slots"/>: the window's size (Chests.txt steps).</item>
    ///   <item><see cref="Unsolicited"/>: the server always sends false [?].</item>
    ///   <item><see cref="Items"/>: the items, in a block with its byte length in front (<see cref="ChestItems"/>).</item>
    /// </list>
    /// </summary>
    [ZoneMessage(ZoneBase.Chest, ChestSub.InventoryListResponse, Direction.ToClient)]
    public sealed class ChestInventoryListResponse : ZoneMessage
    {
        public const uint Opened = 1, AccessDenied = 4;

        public uint Result { get; set; }
        public ulong Owner { get; set; }
        public ulong Chest { get; set; }
        public ulong Inventory { get; set; }
        public uint TitleTextId { get; set; }
        public uint Slots { get; set; }
        public bool Unsolicited { get; set; }
        public List<ChestItemEntry> Items { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Owner = reader.ReadU64();
            Chest = reader.ReadU64();
            Inventory = reader.ReadU64();
            TitleTextId = reader.ReadU32();
            Slots = reader.ReadU32();
            Unsolicited = reader.ReadBool();
            Items = ChestItems.ReadBlock(reader).ReadRecords<ChestItemEntry>(1);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteU64(Owner);
            writer.WriteU64(Chest);
            writer.WriteU64(Inventory);
            writer.WriteU32(TitleTextId);
            writer.WriteU32(Slots);
            writer.WriteBool(Unsolicited);
            ChestItems.WriteBlock(writer, w => w.WriteRecords(Items));
        }
    }
}
