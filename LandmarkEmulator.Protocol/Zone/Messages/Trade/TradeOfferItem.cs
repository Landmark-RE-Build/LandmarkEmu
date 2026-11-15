// TradeBase 0x3E sub 0x8 (C→S): TradeOfferItem (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeOfferItemPacket, 0x3E sub 0x8, C→S (the 0.589 and 0.695 clients) [P class and number]. An item stack put into (count 0: taken out of) the offer. Layout:
    /// <c>{u32 tradeId, u64 item, u32 count}</c>. Handled by WorldServer Network/Handlers/Social/TradeHandler (Game/Social/Trades.cs). Strict, as the server always read it (a short body was dropped); bytes after the fields were never read and are the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.OfferItem, Direction.ToServer)]
    public sealed class TradeOfferItem : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        /// <summary>The item guid.</summary>
        public ulong Item { get; set; }

        /// <summary>How many of the stack (0 = taken out).</summary>
        public uint Count { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
            Item = reader.ReadU64();
            Count = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
            writer.WriteU64(Item);
            writer.WriteU32(Count);
            writer.WriteBytes(Tail);
        }
    }
}
