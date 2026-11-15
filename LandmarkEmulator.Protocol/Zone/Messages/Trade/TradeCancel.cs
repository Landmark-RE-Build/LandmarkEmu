// TradeBase 0x3E sub 0x7 (C→S): TradeCancel (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeCancelPacket, 0x3E sub 0x7, C→S (the 0.589 and 0.695 clients) [P class and number]. The trade window's Cancel (World channel). Layout:
    /// <c>{u32 tradeId}</c>. Handled by WorldServer Network/Handlers/Social/TradeHandler (Game/Social/Trades.cs). Strict, as the server always read it (a short body was dropped); bytes after the fields were never read and are the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.Cancel, Direction.ToServer)]
    public sealed class TradeCancel : ZoneMessage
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
