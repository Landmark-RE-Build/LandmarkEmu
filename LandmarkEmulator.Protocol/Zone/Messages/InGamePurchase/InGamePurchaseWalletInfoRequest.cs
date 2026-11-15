// InGamePurchaseBase 0x45 sub 0x0B (C→S): the client asks for its wallet (rewrite Phase 4 lane L8; the family's legacy
// InGamePurchaseRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WalletInfoRequest, 0x45 sub 0x0B, C→S [P]. Sent by the store screens (Lua
    /// InGamePurchaseStoreScreen.RequestWalletInfo FUN_1435ea7e0; the browser's OnHide FUN_143261420). The zone answers
    /// it in both commerce modes with <see cref="InGamePurchaseWalletInfoResponse"/>
    /// (Game/Economy/Commerce.SendWalletInfo: the Lumens are this world's). The server never read its body (<see
    /// cref="Tail"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdWalletInfoRequest, Direction.ToServer)]
    public sealed class InGamePurchaseWalletInfoRequest : ZoneMessage
    {
        /// <summary>The body, which the server never read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
