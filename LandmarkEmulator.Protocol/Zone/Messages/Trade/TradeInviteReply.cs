// TradeBase 0x3E sub 0x3 (C→S): TradeInviteReply (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeInviteReplyPacket, 0x3E sub 0x3, C→S (the 0.589 and 0.695 clients) [P class and number]. The invited player answers the trade popup (World channel). Layout:
    /// <c>{u32 tradeId, bool accept}</c>. Handled by WorldServer Network/Handlers/Social/TradeHandler (Game/Social/Trades.cs). Strict, as the server always read it (a short body was dropped); bytes after the fields were never read and are the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.InviteReply, Direction.ToServer)]
    public sealed class TradeInviteReply : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        /// <summary>Accepted.</summary>
        public bool Accept { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
            Accept = reader.ReadBool();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
            writer.WriteBool(Accept);
            writer.WriteBytes(Tail);
        }
    }
}
