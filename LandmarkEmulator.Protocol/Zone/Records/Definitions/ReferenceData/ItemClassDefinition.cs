// ItemClassDefinition.cs: one item class of the ReferenceData item class list (rewrite step S2, the definition codecs;
// docs/refactor-plan.md, "Static data"). The server sends an empty list, so no captured entry exists yet.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of <see cref="ItemClassList"/>: the u32 key of the client's item class map, then a record of seven
    /// u32 fields, 32 bytes. The 0.695 client reads the list in its list reader (the record reader reads seven u32 in
    /// a row); its own writer of the same packet writes the same order.
    /// When the client builds the list from its own data file it stores the record's first column as the key as well.
    ///
    /// <para>Only <see cref="Id"/> is known. The six other fields are the data file's next six columns, whose meaning is
    /// not traced (OPEN-LEADS); they keep their place as <c>UnknownNN</c>, named by their offset in this wire entry.
    /// The server sends the list empty (<see cref="ItemClassList"/>), so no live value of any of them is known.</para>
    /// </summary>
    public sealed class ItemClassDefinition : IZoneRecord
    {
        /// <summary>The bytes one entry takes on the wire.</summary>
        public const uint WireSize = 32;

        /// <summary>The key of the client's item class map entry (written before the record; the client's own loader
        /// sets it to <see cref="Id"/>).</summary>
        public uint Key { get; set; }

        /// <summary>Record +0x00: the item class id.</summary>
        public uint Id { get; set; }

        /// <summary>Record +0x04 (meaning not traced).</summary>
        public uint Unknown08 { get; set; }

        /// <summary>Record +0x08 (meaning not traced).</summary>
        public uint Unknown0C { get; set; }

        /// <summary>Record +0x0C (meaning not traced).</summary>
        public uint Unknown10 { get; set; }

        /// <summary>Record +0x10 (meaning not traced).</summary>
        public uint Unknown14 { get; set; }

        /// <summary>Record +0x14 (meaning not traced).</summary>
        public uint Unknown18 { get; set; }

        /// <summary>Record +0x18 (meaning not traced).</summary>
        public uint Unknown1C { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadUInt();
            Id = reader.ReadUInt();
            Unknown08 = reader.ReadUInt();
            Unknown0C = reader.ReadUInt();
            Unknown10 = reader.ReadUInt();
            Unknown14 = reader.ReadUInt();
            Unknown18 = reader.ReadUInt();
            Unknown1C = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Key);
            writer.Write(Id);
            writer.Write(Unknown08);
            writer.Write(Unknown0C);
            writer.Write(Unknown10);
            writer.Write(Unknown14);
            writer.Write(Unknown18);
            writer.Write(Unknown1C);
        }
    }
}
