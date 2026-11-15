// TradeBase 0x3E sub 0x5 (S→C): TradeEndSession (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeEndSessionPacket, 0x3E sub 0x5, S→C (the 0.589 and 0.695 clients) [P class and number]. The trade window closes. Layout:
    /// <c>{u32 tradeId}</c>. Sent by the world (Game/Social/Trades.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.EndSession, Direction.ToClient)]
    public sealed class TradeEndSession : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
        }
    }
}
