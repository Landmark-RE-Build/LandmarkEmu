// One entry of a design's cell list, TemplateBase 0xF0 sub 5 (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs walked by hand). A record of this family only, so it lives next to its messages.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One cell of a design's block list (<see cref="TemplateVoxelDataResponse.Cells"/>): <c>{u64 cell, u64 cell, u32
    /// type, i32 length, packed blob (changed mask + format-2 block), u32 more for types 2 and 3}</c>. The cell id appears
    /// twice (the same cell again); a design saved in game is one entry, a prefab spans many.
    /// </summary>
    public sealed class TemplateCellEntry : IZoneRecord
    {
        /// <summary>An entry with an empty blob and no extra u32 (the list read's count check).</summary>
        public const uint MinimumSize = 24;

        public ulong Cell { get; set; }
        /// <summary>The second cell id (the same cell again).</summary>
        public ulong Cell2 { get; set; }
        public uint Type { get; set; }
        /// <summary>The packed cell (its i32 length first on the wire).</summary>
        public byte[] Blob { get; set; } = Array.Empty<byte>();
        /// <summary>The u32 entries of type 2 and 3 carry after the blob [?] (not written for other types).</summary>
        public uint Extra { get; set; }

        private bool HasExtra => Type is 2 or 3;

        public void Read(GamePacketReader reader)
        {
            Cell = reader.ReadU64();
            Cell2 = reader.ReadU64();
            Type = reader.ReadU32();
            int length = reader.ReadI32();
            if (length < 0)
                throw new InvalidDataException($"a cell entry of {length} bytes");
            Blob = reader.ReadBytes((uint)length);
            Extra = HasExtra ? reader.ReadU32() : 0u;
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Cell);
            writer.WriteU64(Cell2);
            writer.WriteU32(Type);
            writer.WriteI32(Blob.Length);
            writer.WriteBytes(Blob);
            if (HasExtra)
                writer.WriteU32(Extra);
        }

        /// <summary>
        /// A stored block list (u32 n, then the entries) as entries; throws when it does not read, or when bytes follow
        /// the last entry (they would not be sent).
        /// </summary>
        public static List<TemplateCellEntry> ListOf(byte[] cellList)
        {
            var reader = new GamePacketReader(cellList);
            List<TemplateCellEntry> entries = reader.ReadRecords<TemplateCellEntry>(MinimumSize);
            if (reader.BytesRemaining != 0)
                throw new InvalidDataException($"{reader.BytesRemaining} bytes after a cell list of {entries.Count} entries");
            return entries;
        }
    }
}
