// TradeBase 0x3E sub 0xC (S→C): TradeUpdateItemCount (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeUpdateItemCountPacket, 0x3E sub 0xC, S→C (the 0.589 and 0.695 clients) [P class and number]. A stack already in the offer changed count (0 = taken out), to both players. Layout:
    /// <c>{u32 tradeId, u32 sequence, bool mine, u64 item, u32 count, bool unknown0}</c>. Sent by the world (Game/Social/Trades.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.UpdateItemCount, Direction.ToClient)]
    public sealed class TradeUpdateItemCount : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        /// <summary>The trade's change count.</summary>
        public uint Sequence { get; set; }

        /// <summary>The receiver's own side.</summary>
        public bool Mine { get; set; }

        /// <summary>The item guid.</summary>
        public ulong Item { get; set; }

        /// <summary>Its count in the offer.</summary>
        public uint Count { get; set; }

        /// <summary>Always false from the server; meaning open (OPEN-LEADS).</summary>
        public bool Unknown0 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
            Sequence = reader.ReadU32();
            Mine = reader.ReadBool();
            Item = reader.ReadU64();
            Count = reader.ReadU32();
            Unknown0 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
            writer.WriteU32(Sequence);
            writer.WriteBool(Mine);
            writer.WriteU64(Item);
            writer.WriteU32(Count);
            writer.WriteBool(Unknown0);
        }
    }
}
