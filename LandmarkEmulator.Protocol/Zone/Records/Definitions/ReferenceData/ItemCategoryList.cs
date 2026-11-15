// ItemCategoryList.cs: the body of ReferenceData sub 2, the item category definitions (rewrite step S2, the
// definition codecs; docs/refactor-plan.md, "Static data"). The server sends the captured body at login.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The item category definitions, ReferenceData 0x2F sub 2 (ItemCategoryDefinitions), from the byte after the u16
    /// sub. Three lists, each a u32 count and fixed-size entries:
    /// <list type="number">
    ///   <item><see cref="Categories"/>: <see cref="ItemCategoryDefinition"/>, 25 bytes each;</item>
    ///   <item><see cref="Groups"/>: <see cref="ItemCategoryGroupDefinition"/>, 30 bytes each;</item>
    ///   <item><see cref="GroupLinks"/>: <see cref="ItemCategoryGroupLink"/>, 8 bytes each.</item>
    /// </list>
    /// This is the layout of the 0.695 client's reader (which reads the three lists into its category
    /// manager) and of its own writer of the packet (the three list writers in that order). The
    /// capture (<c>39-ReferenceDataItemCategoryDefinitions</c>) holds 158 categories, 52 groups and 158 links and ends
    /// exactly after the last link.
    ///
    /// <para>The order of every list is kept: the client gets the entries as captured.</para>
    /// </summary>
    public sealed class ItemCategoryList : IZoneRecord
    {
        /// <summary>The categories, in wire order.</summary>
        public List<ItemCategoryDefinition> Categories { get; set; } = new();

        /// <summary>The category groups, in wire order.</summary>
        public List<ItemCategoryGroupDefinition> Groups { get; set; } = new();

        /// <summary>The group-to-category map entries, in wire order.</summary>
        public List<ItemCategoryGroupLink> GroupLinks { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            Categories = ReferenceDataLists.Read<ItemCategoryDefinition>(reader, ItemCategoryDefinition.WireSize, "item categories");
            Groups = ReferenceDataLists.Read<ItemCategoryGroupDefinition>(reader, ItemCategoryGroupDefinition.WireSize, "item category groups");
            GroupLinks = ReferenceDataLists.Read<ItemCategoryGroupLink>(reader, ItemCategoryGroupLink.WireSize, "item category group links");
        }

        public void Write(GamePacketWriter writer)
        {
            ReferenceDataLists.Write(writer, Categories);
            ReferenceDataLists.Write(writer, Groups);
            ReferenceDataLists.Write(writer, GroupLinks);
        }
    }
}
