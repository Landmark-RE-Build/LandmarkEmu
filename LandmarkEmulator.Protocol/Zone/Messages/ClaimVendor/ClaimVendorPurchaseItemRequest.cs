// ClaimVendorBase 0x112 sub 7 (C→S) (rewrite Phase 4 lane L8; the layout Game/Economy/Vendors.cs read by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorPurchaseItemRequest, 0x112 sub 7, C→S [P]: ClaimVendorScreen.BuyItem; answered with <see
    /// cref="ClaimVendorPurchaseItemResponse"/>. Layout: <c>{u64 vendor, u64 listing, u32 quantity}</c>. <para>Lenient,
    /// as the server always read it: a body shorter than the vendor guid sets <see cref="ZoneMessage.Truncated"/> (the
    /// server ignores it). A body that holds the vendor but not the 12 bytes after it sets <see
    /// cref="FieldsTruncated"/> (the server logged it and went on, as for an unknown sub). Bytes after the fields,
    /// never read, are <see cref="Tail"/>. Handled by Game/Economy/Vendors (only while vendor shops are on).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.PurchaseItemRequest, Direction.ToServer)]
    public sealed class ClaimVendorPurchaseItemRequest : ZoneMessage
    {
        /// <summary>The vendor prop's guid.</summary>
        public ulong Vendor { get; set; }

        /// <summary>The listing bought from.</summary>
        public ulong ListingId { get; set; }

        /// <summary>How many (0 buys one).</summary>
        public uint Quantity { get; set; }

        /// <summary>
        /// The body held the vendor but not the 12 bytes of the request's fields: the server logs it as it logged an
        /// unknown sub (the bytes after the vendor are the <see cref="Tail"/>).
        /// </summary>
        public bool FieldsTruncated { get; private set; }

        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU64(out ulong vendor))
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Vendor = vendor;
            if (reader.BytesRemaining < 12)
            {
                FieldsTruncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            ListingId = reader.ReadU64();
            Quantity = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: only what Read consumed, then the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Vendor);
                if (!FieldsTruncated)
                {
                    writer.WriteU64(ListingId);
                    writer.WriteU32(Quantity);
                }
            }
            writer.WriteBytes(Tail);
        }
    }
}
