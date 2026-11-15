// ItemCategoryGroupDefinition.cs: one item category group of the ReferenceData item category list (rewrite step S2,
// the definition codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of the group list in <see cref="ItemCategoryList"/>: the u32 key of the client's group map, then the
    /// group record. 30 bytes, fixed size. The 0.695 client reads the list in its group list reader (from the packet
    /// reader); its own writer of the same packet writes the
    /// fields in this order. The field names follow the client's category group data file, which loads the same
    /// record.
    ///
    /// <para>Every captured entry has <see cref="Key"/> equal to <see cref="Id"/>, and both flags 0 or 1
    /// (<see cref="IsMaterialGroup"/> is false and <see cref="LootPinataId"/> 0 in all 52).</para>
    /// </summary>
    public sealed class ItemCategoryGroupDefinition : IZoneRecord
    {
        /// <summary>The bytes one entry takes on the wire.</summary>
        public const uint WireSize = 30;

        /// <summary>The key of the client's group map entry (written before the record). Equal to <see cref="Id"/> in
        /// every captured entry; kept because the wire carries both.</summary>
        public uint Key { get; set; }

        /// <summary>Record +0x08: the group id (<see cref="ItemCategoryDefinition.GroupId"/> refers to it).</summary>
        public uint Id { get; set; }

        /// <summary>Record +0x0C: the text id of the group name.</summary>
        public uint NameId { get; set; }

        /// <summary>Record +0x10: the icon id.</summary>
        public uint IconId { get; set; }

        /// <summary>Record +0x14: the sort order.</summary>
        public uint SortOrder { get; set; }

        /// <summary>Record +0x18 (u8): whether the group is active. The client's record defaults it to true.</summary>
        public bool Active { get; set; } = true;

        /// <summary>Record +0x1C: the loot pinata id (what it selects on the client is not traced; 0 in every captured
        /// group).</summary>
        public uint LootPinataId { get; set; }

        /// <summary>Record +0x20 (u8): whether the group is a material group (false in every captured group).</summary>
        public bool IsMaterialGroup { get; set; }

        /// <summary>Record +0x24: the right-click context id (0 or one of five values near 568,000 in the capture, which
        /// look like text ids; what the client does with it is not traced).</summary>
        public uint RightClickContextId { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadUInt();
            Id = reader.ReadUInt();
            NameId = reader.ReadUInt();
            IconId = reader.ReadUInt();
            SortOrder = reader.ReadUInt();
            Active = reader.ReadBool();
            LootPinataId = reader.ReadUInt();
            IsMaterialGroup = reader.ReadBool();
            RightClickContextId = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Key);
            writer.Write(Id);
            writer.Write(NameId);
            writer.Write(IconId);
            writer.Write(SortOrder);
            writer.Write(Active);
            writer.Write(LootPinataId);
            writer.Write(IsMaterialGroup);
            writer.Write(RightClickContextId);
        }
    }
}
