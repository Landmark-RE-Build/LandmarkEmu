// ClaimVendorBase 0x112 sub 2 (C→S) (rewrite Phase 4 lane L8; the layout Game/Economy/Vendors.cs read by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorSetPriceRequest, 0x112 sub 2, C→S [P]: the owner changes a listing's price; answered with <see
    /// cref="ClaimVendorSetPriceResponse"/>. Layout: <c>{u64 vendor, u32 slot, u64 listing, u32 price}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than the vendor guid sets <see
    /// cref="ZoneMessage.Truncated"/> (the server ignores it). A body that holds the vendor but not the 16 bytes after
    /// it sets <see cref="FieldsTruncated"/> (the server logged it and went on, as for an unknown sub). Bytes after the
    /// fields, never read, are <see cref="Tail"/>. Handled by Game/Economy/Vendors (only while vendor shops are
    /// on).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.SetPriceRequest, Direction.ToServer)]
    public sealed class ClaimVendorSetPriceRequest : ZoneMessage
    {
        /// <summary>The vendor prop's guid.</summary>
        public ulong Vendor { get; set; }

        /// <summary>The bag slot: -1 from SetItemPriceByGuid (0.589 FUN_1435ef300 → FUN_14337ba70), the slot from SetItemPriceBySlot (FUN_1435ef390 → FUN_14337bae0), which no window calls.</summary>
        public uint Slot { get; set; }

        /// <summary>The listing (0 from SetItemPriceBySlot).</summary>
        public ulong ListingId { get; set; }

        /// <summary>The new price per item.</summary>
        public uint Price { get; set; }

        /// <summary>
        /// The body held the vendor but not the 16 bytes of the request's fields: the server logs it as it logged an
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
            if (reader.BytesRemaining < 16)
            {
                FieldsTruncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Slot = reader.ReadU32();
            ListingId = reader.ReadU64();
            Price = reader.ReadU32();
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
                    writer.WriteU32(Slot);
                    writer.WriteU64(ListingId);
                    writer.WriteU32(Price);
                }
            }
            writer.WriteBytes(Tail);
        }
    }
}
