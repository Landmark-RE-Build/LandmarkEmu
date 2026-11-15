// TradeBase 0x3E sub 0x1 (C→S): TradeInitiate (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeInitiatePacket, 0x3E sub 0x1, C→S (the 0.589 and 0.695 clients) [P class and number]. Lua InitiateTradeByGuid: invite the target (World channel). Layout:
    /// <c>{u64 target}</c>. Handled by WorldServer Network/Handlers/Social/TradeHandler (Game/Social/Trades.cs). Strict, as the server always read it (a short body was dropped); bytes after the fields were never read and are the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.Initiate, Direction.ToServer)]
    public sealed class TradeInitiate : ZoneMessage
    {
        /// <summary>The invited character.</summary>
        public ulong Target { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Target = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Target);
            writer.WriteBytes(Tail);
        }
    }
}
