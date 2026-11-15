// InGamePurchaseBase 0x45 sub 0x41 (S→C): a product to peer-review (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Commerce.Review.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ReviewProductResponse, 0x45 sub 0x41 (0.589 0x40), S→C [P] (FUN_1431a7fc0, reader FUN_1431834e0). Layout:
    /// <c>{<see cref="CommerceProduct"/>, u32 products waiting}</c>. With a product (id ≠ 0) the client queues its own Game
    /// Action Queue popup GaqItemMarketplaceItemReviewRequest ("GAQMarketplaceItemReviewsPending" with the count), which
    /// opens PlayerStudioItemReview; the empty product leaves the popup off. The answer to GetProductForReview 0x40, from
    /// the world (Game/Economy/Commerce; the copy is anonymous: no creator name) or the commerce service.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.ReviewProductResponse, Direction.ToClient)]
    public sealed class InGamePurchaseReviewProductResponse : ZoneMessage
    {
        public CommerceProduct Product { get; set; } = new();

        /// <summary>How many products wait for this player's review.</summary>
        public uint Waiting { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Product = reader.ReadRecord<CommerceProduct>();
            Waiting = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Product);
            writer.WriteU32(Waiting);
        }
    }
}
