// TradeBase 0x3E sub 2 (S→C): the trade invitation (rewrite Phase 4, lane L1b; Game/Social/Trades.cs and the
// world-channel TradeBroker wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TradeInvitePacket, 0x3E sub 2, S→C (the 0.589 and 0.695 clients) [P class and number]: the
    /// invited player's popup. Layout: <c>{NameBlock inviter, u32 trade}</c>; the server sends the inviter's name as the
    /// first name, the rest 0 / "" (the zone's SendSelfToClient.CharacterIdentity form). Sent by the world
    /// (Game/Social/Trades.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Trade, TradeSub.Invite, Direction.ToClient)]
    public sealed class TradeInvite : ZoneMessage
    {
        /// <summary>Who invites.</summary>
        public NameBlock Inviter { get; set; } = new();

        /// <summary>The trade.</summary>
        public uint TradeId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Inviter = reader.ReadRecord<NameBlock>();
            TradeId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Inviter);
            writer.WriteU32(TradeId);
        }
    }
}
