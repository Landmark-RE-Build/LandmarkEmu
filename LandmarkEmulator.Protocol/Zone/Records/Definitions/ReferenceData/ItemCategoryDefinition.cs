// ItemCategoryDefinition.cs: one item category of the ReferenceData item category list (rewrite step S2, the
// definition codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of the category list in <see cref="ItemCategoryList"/>: the u32 key of the client's category map, then
    /// the category record. 25 bytes, fixed size. The 0.695 client reads the list in its category list reader (from the
    /// packet reader); its own writer of the same packet
    /// writes the fields in this order. The client loads the same records from its category data file when it builds
    /// the list itself, which names the fields.
    ///
    /// <para>Every captured entry has <see cref="Key"/> equal to <see cref="Id"/> and <see cref="Active"/> 0 or 1.</para>
    /// </summary>
    public sealed class ItemCategoryDefinition : IZoneRecord
    {
        /// <summary>The bytes one entry takes on the wire.</summary>
        public const uint WireSize = 25;

        /// <summary>The key of the client's category map entry (written before the record). Equal to <see cref="Id"/>
        /// in every captured entry; kept as its own field because the wire carries both.</summary>
        public uint Key { get; set; }

        /// <summary>Record +0x08: the category id (the id item definitions refer to).</summary>
        public uint Id { get; set; }

        /// <summary>Record +0x0C: the category group (<see cref="ItemCategoryGroupDefinition.Id"/>). The captured list
        /// has categories in group 0, which is not in the group list.</summary>
        public uint GroupId { get; set; }

        /// <summary>Record +0x10: the text id of the category name.</summary>
        public uint NameId { get; set; }

        /// <summary>Record +0x14: the icon id; 0 for 147 of the 158 captured categories.</summary>
        public uint IconId { get; set; }

        /// <summary>Record +0x18: the sort order.</summary>
        public uint SortOrder { get; set; }

        /// <summary>Record +0x1C (u8): whether the category is active. The client's record defaults it to true.</summary>
        public bool Active { get; set; } = true;

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadUInt();
            Id = reader.ReadUInt();
            GroupId = reader.ReadUInt();
            NameId = reader.ReadUInt();
            IconId = reader.ReadUInt();
            SortOrder = reader.ReadUInt();
            Active = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Key);
            writer.Write(Id);
            writer.Write(GroupId);
            writer.Write(NameId);
            writer.Write(IconId);
            writer.Write(SortOrder);
            writer.Write(Active);
        }
    }
}
