// InGamePurchaseBase 0x45 sub 0x32 (C→S): the owner takes a product off (rewrite Phase 4 lane L8; Game/Economy/
// Commerce.Products.cs and the commerce service's ProductService read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceProductRemove, 0x45 sub 0x32 (0.589 0x31, FUN_1431b8620), C→S [P]: <c>{u64 product}</c>, sent only for a
    /// product with a BundleId (a listed design, or Remove from Gallery for a build site). No answer. Anything after the
    /// product is kept as <see cref="Tail"/>. Lenient, as the server always read it: a body shorter than the u64 sets
    /// <see cref="ZoneMessage.Truncated"/> (its bytes are the <see cref="Tail"/>) and is ignored.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.ProductRemove, Direction.ToServer)]
    public sealed class InGamePurchaseProductRemove : ZoneMessage
    {
        public ulong Product { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU64(out ulong product))
                Truncated = true;
            Product = product;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU64(Product);
            writer.WriteBytes(Tail);
        }
    }
}
