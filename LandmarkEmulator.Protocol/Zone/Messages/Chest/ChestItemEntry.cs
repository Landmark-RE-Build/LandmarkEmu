// One item of a chest's list or add packet, ChestBase 0xFF (Phase 4 lane L3; a record of this family only, so it lives
// next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One chest item of <see cref="ChestInventoryListResponse"/> / <see cref="ChestItemAdd"/>: <c>{bool definition
    /// follows, item record}</c> (0.589 FUN_142dab870 reads the pair per item, no trailing byte) [P]. The server always
    /// sends false; what follows a true is not decoded [?]. The record is the bag's item record with owner type 3 (in a
    /// chest) and the chest as its inventory and chest owner (Game/Fixtures/Chests.ToPacket); such an item has no extra
    /// byte (<see cref="InventoryItem.HasExtra"/>), so <see cref="InventoryItem.Write"/> is the bare record.
    /// </summary>
    public sealed class ChestItemEntry : IZoneRecord
    {
        public bool DefinitionFollows { get; set; }
        public InventoryItem Item { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            DefinitionFollows = reader.ReadBool();
            Item = new InventoryItem();
            Item.Read(reader);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteBool(DefinitionFollows);
            Item.Write(writer);
        }
    }
}
