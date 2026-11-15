// TradeBase 0x3E sub 0xB (S→C): a stack joins an offer (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote it by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeUpdateAddItemPacket, 0x3E sub 0xB, S→C (the 0.589 and 0.695 clients) [P class and
    /// number]: a stack new to a side's offer, to both players. Layout: <c>{u32 trade, u32 sequence, bool mine, item record,
    /// bool}</c>. The item record is the bare record (<see cref="InventoryItem.WriteRecord"/>, never the login list's extra
    /// byte: with it the trade window dropped the update) with the offered count. The last bool is always false from the
    /// server, meaning open (OPEN-LEADS). Sent by the world (Game/Social/Trades.cs).
    /// <para>Read: <see cref="InventoryItem.Read"/> reads the extra byte for a bag item (<see cref="InventoryItem.HasExtra"/>),
    /// which here is the last bool; it is moved to <see cref="Unknown0"/>, so the model reads what it writes.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.UpdateAddItem, Direction.ToClient)]
    public sealed class TradeUpdateAddItem : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        /// <summary>The trade's change count.</summary>
        public uint Sequence { get; set; }

        /// <summary>The receiver's own side.</summary>
        public bool Mine { get; set; }

        /// <summary>The offered stack (its count is the count offered).</summary>
        public InventoryItem Item { get; set; } = new();

        /// <summary>Always false from the server; meaning open (OPEN-LEADS).</summary>
        public bool Unknown0 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
            Sequence = reader.ReadU32();
            Mine = reader.ReadBool();
            Item = new InventoryItem();
            Item.Read(reader);
            if (Item.HasExtra)
            {
                // The byte InventoryItem.Read took as the login list's extra byte is this packet's last bool.
                Unknown0 = Item.Extra.Flag161;
                Item.Extra = new InventoryItem.ExtraData();
            }
            else
                Unknown0 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
            writer.WriteU32(Sequence);
            writer.WriteBool(Mine);
            Item.WriteRecord(writer);
            writer.WriteBool(Unknown0);
        }
    }
}
