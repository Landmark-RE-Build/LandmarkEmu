// ClaimVendorBase 0x112 sub 4 (C→S) (rewrite Phase 4 lane L8; the layout Game/Economy/Vendors.cs read by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorListItemRequest, 0x112 sub 4, C→S [P]: ClaimVendorScreen.ListItem (0.589 FUN_14353ced0 →
    /// FUN_1432ce850; 0.695 LuaClaimVendor FUN_1435eeeb0 → FUN_14337b640; the 0.695 install's developer window
    /// UI/TestMod/TestGrid.lua calls it with the slot and the count); answered with <see
    /// cref="ClaimVendorListItemResponse"/>. Layout: <c>{u64 vendor, u32 slot, u32 price, u32 count}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than the vendor guid sets <see
    /// cref="ZoneMessage.Truncated"/> (the server ignores it). A body that holds the vendor but not the 12 bytes after
    /// it sets <see cref="FieldsTruncated"/> (the server logged it and went on, as for an unknown sub). Bytes after the
    /// fields, never read, are <see cref="Tail"/>. Handled by Game/Economy/Vendors (only while vendor shops are
    /// on).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.ListItemRequest, Direction.ToServer)]
    public sealed class ClaimVendorListItemRequest : ZoneMessage
    {
        /// <summary>The vendor prop's guid.</summary>
        public ulong Vendor { get; set; }

        /// <summary>The bag slot of the item.</summary>
        public uint Slot { get; set; }

        /// <summary>The price per item; 0 opens the client's "How much would you like to list this item for?" dialog, which sends the request again with the price.</summary>
        public uint Price { get; set; }

        /// <summary>How many (0: the whole stack).</summary>
        public uint Count { get; set; }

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
            Slot = reader.ReadU32();
            Price = reader.ReadU32();
            Count = reader.ReadU32();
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
                    writer.WriteU32(Price);
                    writer.WriteU32(Count);
                }
            }
            writer.WriteBytes(Tail);
        }
    }
}
