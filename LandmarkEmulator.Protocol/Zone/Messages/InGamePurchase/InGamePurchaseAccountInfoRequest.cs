// InGamePurchaseBase 0x45 sub 0x1A (C→S): the commerce account (rewrite Phase 4 lane L8; the family's legacy
// InGamePurchaseRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AcccountInfoRequest (the id table's spelling), 0x45 sub 0x1A, C→S [P]. Answered with <see
    /// cref="InGamePurchaseAccountInfoResponse"/> by the commerce back end (Game/Economy/Commerce, or the commerce
    /// service, which gets the body as sent). The server never read its body (<see cref="Tail"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdAcccountInfoRequest, Direction.ToServer)]
    public sealed class InGamePurchaseAccountInfoRequest : ZoneMessage
    {
        /// <summary>The body, which the server never read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
