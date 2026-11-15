// TradeBase 0x3E sub 0xF (S→C): the invitation was declined (rewrite Phase 4, lane L1b; Game/Social/Trades.cs and the
// world-channel TradeBroker wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeRejectedPacket, 0x3E sub 0xF, S→C (the 0.589 and 0.695 clients) [P class and number]:
    /// to the inviter, when the invited player declined. Layout: <c>{NameBlock who declined}</c> (the name as the first
    /// name). Sent by the world (Game/Social/Trades.cs) and by the world-channel trade broker
    /// (LandmarkEmulator.WorldChannel/TradeBroker.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.Rejected, Direction.ToClient)]
    public sealed class TradeRejected : ZoneMessage
    {
        /// <summary>Who declined.</summary>
        public NameBlock Decliner { get; set; } = new();

        public override void Read(GamePacketReader reader) => Decliner = reader.ReadRecord<NameBlock>();

        public override void Write(GamePacketWriter writer) => writer.WriteRecord(Decliner);
    }
}
