// InGamePurchaseBase 0x45 sub 0x40 (C→S): the client asks for a product to peer-review (rewrite Phase 4 lane L8; the
// server routed it by its sub before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GetProductForReviewRequest, 0x45 sub 0x40 (0.589 0x3F), C→S [P]: no body; the client asks by itself (commerce tick
    /// FUN_1431a64b0, once per session and again after each vote). Bytes after the sub, which the server never read, are
    /// kept as <see cref="Tail"/>. Answered with <see cref="InGamePurchaseReviewProductResponse"/>, from the world
    /// (Game/Economy/Commerce) or the commerce service; the zone answers a player who may not review.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.GetProductForReview, Direction.ToServer)]
    public sealed class InGamePurchaseGetProductForReview : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
