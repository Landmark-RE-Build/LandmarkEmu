// One row of the materials offer, TemplateBase 0xF0 sub 0x1E (rewrite Phase 4 lane L7; a record of this family only, so
// it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>One row of <see cref="TemplateMaterialsDataResponse"/>: a Lumen Station bundle recipe and how often.</summary>
    public sealed class TemplateMaterialsOffer : IZoneRecord
    {
        /// <summary>The fixed size of one row (the list read's count check).</summary>
        public const uint MinimumSize = 32;

        public uint Recipe { get; set; }
        public uint Crafts { get; set; }
        public uint Lumens { get; set; }
        public uint Item { get; set; }
        public uint ItemsCrafted { get; set; }
        public uint ItemsNeeded { get; set; }
        public uint ImageSetId { get; set; }
        public uint NameId { get; set; }

        public void Read(GamePacketReader reader)
        {
            Recipe = reader.ReadU32();
            Crafts = reader.ReadU32();
            Lumens = reader.ReadU32();
            Item = reader.ReadU32();
            ItemsCrafted = reader.ReadU32();
            ItemsNeeded = reader.ReadU32();
            ImageSetId = reader.ReadU32();
            NameId = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Recipe);
            writer.WriteU32(Crafts);
            writer.WriteU32(Lumens);
            writer.WriteU32(Item);
            writer.WriteU32(ItemsCrafted);
            writer.WriteU32(ItemsNeeded);
            writer.WriteU32(ImageSetId);
            writer.WriteU32(NameId);
        }
    }
}
