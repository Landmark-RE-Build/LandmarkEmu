// ItemCategoryGroupLink.cs: one entry of the group-to-category map at the end of the ReferenceData item category
// list (rewrite step S2, the definition codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of the third list in <see cref="ItemCategoryList"/>: a group id and one category in that group, 8 bytes.
    /// The client keeps these in a multimap from group to category (several entries share a group); its link list reader
    /// (called from the packet reader) and its own writer write the map entry's key
    /// first, then its value.
    ///
    /// <para>In the capture the 158 links are exactly (category <see cref="ItemCategoryDefinition.GroupId"/>, category
    /// <see cref="ItemCategoryDefinition.Id"/>) for every category, in the category list's order, so they could be
    /// derived; they are kept as sent because the wire carries them separately.</para>
    /// </summary>
    public sealed class ItemCategoryGroupLink : IZoneRecord
    {
        /// <summary>The bytes one entry takes on the wire.</summary>
        public const uint WireSize = 8;

        /// <summary>The map key: the group (<see cref="ItemCategoryGroupDefinition.Id"/>, or 0 for the ungrouped
        /// categories).</summary>
        public uint GroupId { get; set; }

        /// <summary>The map value: a category in that group (<see cref="ItemCategoryDefinition.Id"/>).</summary>
        public uint CategoryId { get; set; }

        public void Read(GamePacketReader reader)
        {
            GroupId = reader.ReadUInt();
            CategoryId = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(GroupId);
            writer.Write(CategoryId);
        }
    }
}
