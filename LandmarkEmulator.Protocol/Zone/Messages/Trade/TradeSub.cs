// The sub-opcodes of the Trade family 0x3E (rewrite Phase 4, lane L1b; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of TradeBase 0x3E (u8 sub). Written by hand, next to the family's messages: the client's packet-id
    /// tables do not name this family's subs (the research trace's coverage table does, 0.589 and 0.695 alike), so
    /// tools/refactor/zone_subs.py generates no <c>Zone/Subs/TradeSub.cs</c>. Initiate, InviteReply and Cancel come on the
    /// World channel (the world-channel trade broker), the rest on Zone.
    /// </summary>
    public static class TradeSub
    {
        public const uint Initiate = 0x1;
        public const uint Invite = 0x2;
        public const uint InviteReply = 0x3;
        public const uint StartSession = 0x4;
        public const uint EndSession = 0x5;
        public const uint Accept = 0x6;
        public const uint Cancel = 0x7;
        public const uint OfferItem = 0x8;
        public const uint CoinCount = 0x9;
        public const uint UpdateCoinCount = 0xA;
        public const uint UpdateAddItem = 0xB;
        public const uint UpdateItemCount = 0xC;
        public const uint UpdateAccept = 0xD;
        public const uint Message = 0xE;
        public const uint Rejected = 0xF;
    }
}
