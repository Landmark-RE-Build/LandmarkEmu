// ReferenceDataLists.cs: the list framing the reference-data codecs share (rewrite step S2, the definition codecs;
// docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// A u32 count followed by that many fixed-size records, the framing of every list in the ReferenceData bodies
    /// (<see cref="ItemCategoryList"/>, <see cref="ItemClassList"/>). A count larger than <c>bytes left / entry
    /// size</c> is a truncated or forged body: it is refused before anything is allocated (the rule
    /// <see cref="GamePacketReader.ReadBytes"/> applies to lengths), instead of reading a partial list or reserving
    /// room for a count of ~4 billion.
    /// </summary>
    internal static class ReferenceDataLists
    {
        /// <summary>Reads a u32 count and that many records of <paramref name="entrySize"/> bytes each.</summary>
        /// <exception cref="EndOfStreamException">The body is shorter than <c>count × entrySize</c>.</exception>
        public static List<T> Read<T>(GamePacketReader reader, uint entrySize, string list) where T : IZoneRecord, new()
        {
            uint count = reader.ReadUInt();
            if (count > reader.BytesRemaining / entrySize)
                throw new EndOfStreamException(
                    $"{list}: {count} entries of {entrySize} bytes wanted, {reader.BytesRemaining} bytes left.");
            var records = new List<T>((int)count);
            for (uint i = 0; i < count; i++)
            {
                var record = new T();
                record.Read(reader);
                records.Add(record);
            }
            return records;
        }

        /// <summary>Writes the u32 count of <paramref name="records"/>, then each record.</summary>
        public static void Write<T>(GamePacketWriter writer, List<T> records) where T : IZoneRecord
        {
            writer.Write((uint)records.Count);
            foreach (T record in records)
                record.Write(writer);
        }
    }
}
