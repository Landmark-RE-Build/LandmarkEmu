// TradeBase 0x3E sub 0xE (S→C): TradeMessage (rewrite Phase 4, lane L1b; Game/Social/Trades.cs wrote / read it
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeMessagePacket, 0x3E sub 0xE, S→C (the 0.589 and 0.695 clients) [P class and number]. A TradeMessage code the client explains (FUN_14358ee50 case 0xE): 1 TradeCanceled, 2 PartnerDisconnected, 3 / 4 the partner's / your offer invalid, 6 TradeCompleted, 7 TradeChangedAfterAccept, 8 / 9 you / the partner entered an instanced zone (both close the window), 10 TradeCannotAcceptFullInventory. Layout:
    /// <c>{u8 code}</c>. Sent by the world (Game/Social/Trades.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.Message, Direction.ToClient)]
    public sealed class TradeMessage : ZoneMessage
    {
        /// <summary>The message code.</summary>
        public byte Code { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Code = reader.ReadU8();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU8(Code);
        }
    }
}
