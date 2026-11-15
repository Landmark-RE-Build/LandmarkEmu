// TradeBase 0x3E sub 0xD (S→C): TradeUpdateAccept (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeUpdateAcceptPacket, 0x3E sub 0xD, S→C (the 0.589 and 0.695 clients) [P class and number]. A side accepted: false to the player who accepted, true to the partner (the server's use). Layout:
    /// <c>{u32 tradeId, bool partner}</c>. Sent by the world (Game/Social/Trades.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.UpdateAccept, Direction.ToClient)]
    public sealed class TradeUpdateAccept : ZoneMessage
    {
        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        /// <summary>The acceptance shown is the partner's.</summary>
        public bool Partner { get; set; }

        public override void Read(GamePacketReader reader)
        {
            TradeId = reader.ReadU32();
            Partner = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TradeId);
            writer.WriteBool(Partner);
        }
    }
}
