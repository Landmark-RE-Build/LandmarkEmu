// TradeBase 0x3E sub 4 (S→C): the trade window opens (rewrite Phase 4, lane L1b; Game/Social/Trades.cs and the
// world-channel TradeBroker wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeStartSessionPacket, 0x3E sub 4, S→C (the 0.589 and 0.695 clients) [P class and
    /// number]: both players' trade window opens. Layout: <c>{u64 partner, NameBlock partner, u32 trade}</c> (the name as
    /// the first name). Sent by the world (Game/Social/Trades.cs) and by the world-channel trade broker
    /// (LandmarkEmulator.WorldChannel/TradeBroker.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.StartSession, Direction.ToClient)]
    public sealed class TradeStartSession : ZoneMessage
    {
        /// <summary>The trading partner.</summary>
        public ulong Partner { get; set; }

        /// <summary>The partner's name.</summary>
        public NameBlock PartnerName { get; set; } = new();

        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Partner = reader.ReadU64();
            PartnerName = reader.ReadRecord<NameBlock>();
            TradeId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Partner);
            writer.WriteRecord(PartnerName);
            writer.WriteU32(TradeId);
        }
    }
}
