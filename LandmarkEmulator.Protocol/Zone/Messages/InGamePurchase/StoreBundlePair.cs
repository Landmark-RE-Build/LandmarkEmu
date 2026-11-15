// An undecoded {u32, u32} pair of two InGamePurchase 0x45 messages, StoreBundles and CommerceSearchResponse (rewrite
// Phase 4 lane L8; a record of this family only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One {u32, u32} pair of a <see cref="StoreBundleDefinition"/> (FUN_143233f30) and of
    /// <see cref="InGamePurchaseCommerceSearchResponse"/> (reader FUN_143184530) [?]: what it holds is not traced; the
    /// server always sends none.
    /// </summary>
    public sealed class StoreBundlePair : IZoneRecord
    {
        /// <summary>The size of one pair on the wire.</summary>
        public const uint MinimumSize = 8;

        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
        }
    }
}
