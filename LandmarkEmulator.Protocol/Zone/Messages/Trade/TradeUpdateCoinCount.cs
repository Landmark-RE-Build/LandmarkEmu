// TradeBase 0x3E sub 0xA (S→C): TradeUpdateCoinCount (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeUpdateCoinCountPacket, 0x3E sub 0xA, S→C (the 0.589 and 0.695 clients) [P class and number]. A side's coin offer, to both players. Layout:
    /// <c>{u32 tradeId, u32 sequence, bool mine, u32 coins}</c>. Sent by the world (Game/Social/Trades.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.UpdateCoinCount, Direction.ToClient)]
    public sealed class TradeUpdateCoinCount : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        /// <summary>The trade's change count.</summary>
        public uint Sequence { get; set; }

        /// <summary>The receiver's own side.</summary>
        public bool Mine { get; set; }

        /// <summary>The coins offered.</summary>
        public uint Coins { get; set; }

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
            Sequence = reader.ReadU32();
            Mine = reader.ReadBool();
            Coins = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
            writer.WriteU32(Sequence);
            writer.WriteBool(Mine);
            writer.WriteU32(Coins);
        }
    }
}
