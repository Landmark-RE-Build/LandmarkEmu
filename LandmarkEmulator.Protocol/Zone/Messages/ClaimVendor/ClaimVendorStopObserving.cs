// ClaimVendorBase 0x112 sub 6 (C→S) (rewrite Phase 4 lane L8; the layout Game/Economy/Vendors.cs read by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorStopObserving, 0x112 sub 6, C→S [P]: the vendor window was closed; the player gets no more updates of
    /// its stock. Layout: <c>{u64 vendor}</c>. <para>Lenient, as the server always read it: a body shorter than the
    /// vendor guid sets <see cref="ZoneMessage.Truncated"/> (the server ignores it). Bytes after the fields, never
    /// read, are <see cref="Tail"/>. Handled by Game/Economy/Vendors (only while vendor shops are on).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.StopObserving, Direction.ToServer)]
    public sealed class ClaimVendorStopObserving : ZoneMessage
    {
        /// <summary>The vendor prop's guid.</summary>
        public ulong Vendor { get; set; }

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
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: only what Read consumed, then the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
                writer.WriteU64(Vendor);
            writer.WriteBytes(Tail);
        }
    }
}
