// InGamePurchaseBase 0x45 sub 0x44 (S→C): the answer to a peer-review vote (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Commerce.Review.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SubmitProductReviewResponse, 0x45 sub 0x44 (0.589 0x43), S→C [P] (FUN_1431a8620, Lua GameEvents:OnReviewComplete).
    /// Layout: <c>{bool ok}</c>. The answer to SubmitProductReview 0x43, from the world (Game/Economy/Commerce) or the
    /// commerce service; false also for a player who may not review.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.SubmitProductReviewResponse, Direction.ToClient)]
    public sealed class InGamePurchaseSubmitProductReviewResponse : ZoneMessage
    {
        public bool Ok { get; set; }

        public override void Read(GamePacketReader reader) => Ok = reader.ReadBool();

        public override void Write(GamePacketWriter writer) => writer.WriteBool(Ok);
    }
}
