// The InGamePurchase 0x45 sub-opcodes of Player Studio / Marketplace that the client's packet-id table does not name
// (rewrite Phase 4 lane L8, the per-family recipe in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The InGamePurchaseBase 0x45 (u16 sub) sub-opcodes of the commerce messages (Player Studio, the account store,
    /// following, the map search, peer review) that the 0.695 client's id table leaves unnamed, so
    /// tools/refactor/zone_subs.py does not generate them into <c>Zone/Subs/InGamePurchaseSub.cs</c>; the store subs it
    /// does name are used from there. Written by hand, next to the family's messages. The numbers are the 0.695 client's
    /// [P]: 0.695 inserted TemplateProductCreate at 0x30 and moved every sub from 0x30 up by one against 0.589 (the 0.589
    /// number in brackets; S→C dispatcher 0.695 FUN_143258f50 cases 0x31..0x4E against 0.589 FUN_1431adf70 0x30..0x4D).
    /// </summary>
    public static class InGamePurchaseCommerceSub
    {
        /// <summary>CommerceConfiguration (S→C; the same number in 0.589).</summary>
        public const uint CommerceConfiguration = 0x2E;
        /// <summary>CommerceProductCreate (C→S; the same number in 0.589).</summary>
        public const uint ProductCreate = 0x2F;
        /// <summary>CommerceTemplateProductCreate (C→S, 0.695 only: its body starts with the ProductCreate body).</summary>
        public const uint TemplateProductCreate = 0x30;
        /// <summary>CommerceProductCreateResponse (S→C; 0.589 0x30).</summary>
        public const uint ProductCreateResponse = 0x31;
        /// <summary>CommerceProductRemove (C→S; 0.589 0x31).</summary>
        public const uint ProductRemove = 0x32;
        /// <summary>CommerceProductUpdate (C→S; 0.589 0x33).</summary>
        public const uint ProductUpdate = 0x34;
        /// <summary>FollowCreator (C→S; 0.589 0x34).</summary>
        public const uint FollowCreator = 0x35;
        /// <summary>UnFollowCreator (C→S; 0.589 0x35).</summary>
        public const uint UnFollowCreator = 0x36;
        /// <summary>CommerceRequestAccountStore (C→S; 0.589 0x36).</summary>
        public const uint RequestAccountStore = 0x37;
        /// <summary>AccountStore (S→C; 0.589 0x38).</summary>
        public const uint AccountStore = 0x39;
        /// <summary>AddFollowing (S→C; 0.589 0x39).</summary>
        public const uint AddFollowing = 0x3A;
        /// <summary>RemoveFollowing (S→C; 0.589 0x3A).</summary>
        public const uint RemoveFollowing = 0x3B;
        /// <summary>CommerceSearch (C→S; 0.589 0x3D).</summary>
        public const uint CommerceSearch = 0x3E;
        /// <summary>CommerceSearchResponse (S→C; 0.589 0x3E).</summary>
        public const uint CommerceSearchResponse = 0x3F;
        /// <summary>GetProductForReviewRequest (C→S, no body; 0.589 0x3F).</summary>
        public const uint GetProductForReview = 0x40;
        /// <summary>ReviewProductResponse (S→C; 0.589 0x40).</summary>
        public const uint ReviewProductResponse = 0x41;
        /// <summary>SubmitProductReview (C→S; 0.589 0x42).</summary>
        public const uint SubmitProductReview = 0x43;
        /// <summary>SubmitProductReviewResponse (S→C; 0.589 0x43).</summary>
        public const uint SubmitProductReviewResponse = 0x44;
    }
}
