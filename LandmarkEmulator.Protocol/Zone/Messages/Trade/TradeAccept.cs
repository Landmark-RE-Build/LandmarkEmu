// TradeBase 0x3E sub 0x6 (C→S): TradeAccept (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeAcceptPacket, 0x3E sub 0x6, C→S (the 0.589 and 0.695 clients) [P class and number]. The trade window's Accept. Layout:
    /// <c>{u32 tradeId}</c>. Handled by WorldServer Network/Handlers/Social/TradeHandler (Game/Social/Trades.cs). Strict, as the server always read it (a short body was dropped); bytes after the fields were never read and are the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.Accept, Direction.ToServer)]
    public sealed class TradeAccept : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
            writer.WriteBytes(Tail);
        }
    }
}
