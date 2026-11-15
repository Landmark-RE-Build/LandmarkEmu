// InGamePurchaseBase 0x45 sub 0x43 (C→S): a peer-review vote (rewrite Phase 4 lane L8; Game/Economy/Commerce.Review.cs
// and the commerce service's ProductService read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SubmitProductReview, 0x45 sub 0x43 (0.589 0x42, FUN_1431c53c0), C→S [P]. Layout: <c>{u64 product, u32 verdict}</c>:
    /// 1 approves, 0 rejects, 2-7 are rejection reasons (whose lists the 0.589 client never fills). Anything after it is
    /// kept as <see cref="Tail"/>. Lenient, as the server always read it: the two reads run inside a try / catch exactly
    /// as the old reader did (the reader throws on a short body), so the same exceptions are thrown and caught; a body
    /// they fail on sets <see cref="ZoneMessage.Truncated"/> (the whole body is the <see cref="Tail"/>) and is answered
    /// "refused". Answered with <see cref="InGamePurchaseSubmitProductReviewResponse"/>, from the world
    /// (Game/Economy/Commerce) or the commerce service.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.SubmitProductReview, Direction.ToServer)]
    public sealed class InGamePurchaseSubmitProductReview : ZoneMessage
    {
        public ulong Product { get; set; }
        public uint Verdict { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            try
            {
                Product = reader.ReadU64();
                Verdict = reader.ReadU32();
            }
            catch (Exception)
            {
                // Nothing of a body that does not read is a field: step back, so the Tail holds all of it.
                Truncated = true;
                Product = 0;
                reader.ReverseBytePosition((int)(start - reader.BytesRemaining));
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: the body as it came, all in the Tail (the mirror of Read on a short body).
            if (!Truncated)
            {
                writer.WriteU64(Product);
                writer.WriteU32(Verdict);
            }
            writer.WriteBytes(Tail);
        }
    }
}
