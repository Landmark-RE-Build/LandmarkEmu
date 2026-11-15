// ItemDefinitionList.cs: the CommandBase 0x4B ItemDefinitions body after its u16 sub (the u32 size, the u32 count and
// the LZ4-wrapped item definition records), with the captured-block cache (rewrite step S2, the item definition
// codec). Plan: docs/refactor-plan.md, "Static data".

using System.Text.Json.Serialization;

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The item definition list of CommandBase 0x4B ItemDefinitions, the body after the opcode and the u16 sub (the
    /// message model owns those): u32 size (the bytes after it), u32 count, then per item one <b>entry</b> {u16 block
    /// length, u16 record length, LZ4 block of the <see cref="ItemDefinitionRecord"/>}. The live dump
    /// (44-CommandBase) holds 2,885 entries and ends exactly after the last one. The client reads the body whole
    /// (u32 size, then the blob) and decompresses each entry with its LZ4 wrapper (FUN_142c19850, 0.695).
    ///
    /// <para><b>LZ4.</b> <see cref="Read"/> decompresses every block and keeps it in <see cref="Cache"/> (see
    /// <see cref="ItemDefinitionBlockCache"/>). <see cref="Write"/> encodes every record and sends its captured block
    /// when the record is unchanged, a literal-only block otherwise (or with no cache), so
    /// <c>Write(Read(body)) == body</c> and an edited record still goes out as a valid block.</para>
    ///
    /// <para><b>Strict.</b> The size is computed on Write and checked on Read; a record that does not end exactly at
    /// the end of its decompressed block, or a block that does not decompress to its stated length, throws
    /// (<see cref="InvalidDataException"/>), as does a short body.</para>
    ///
    /// <para><b>JSON.</b> Only <see cref="Records"/> is data. The cache is not serialized (<c>JsonIgnore</c>): it is
    /// kept beside the JSON and handed back to a list read from it, or the records go out as literal blocks.</para>
    /// </summary>
    public sealed class ItemDefinitionList : IZoneRecord
    {
        /// <summary>The definitions, in list order (the order the client receives them in).</summary>
        public List<ItemDefinitionRecord> Records { get; set; } = new();

        /// <summary>
        /// The captured blocks <see cref="Write"/> reuses; null = none (every record a literal block).
        /// <see cref="Read"/> adds the blocks it reads to it, creating one when it is null.
        /// </summary>
        [JsonIgnore]
        public ItemDefinitionBlockCache Cache { get; set; }

        public void Read(GamePacketReader reader)
        {
            uint size = reader.ReadUInt();
            uint after = reader.BytesRemaining;
            if (size > after)
                throw new InvalidDataException($"Item definition list: size {size}, but only {after} byte(s) follow.");
            uint count = reader.ReadUInt();
            Cache ??= new ItemDefinitionBlockCache();
            var records = new List<ItemDefinitionRecord>();
            for (uint i = 0; i < count; i++)
                records.Add(ReadEntry(reader, Cache, (int)i));
            uint read = after - reader.BytesRemaining;
            if (read != size)
                throw new InvalidDataException($"Item definition list: size {size}, but the count and entries take {read} byte(s).");
            Records = records;
        }

        public void Write(GamePacketWriter writer)
        {
            var entries = new GamePacketWriter();
            foreach (ItemDefinitionRecord record in Records ?? new List<ItemDefinitionRecord>())
                WriteEntry(entries, record, Cache);
            byte[] bytes = entries.ToArray();
            writer.Write((uint)(4 + bytes.Length));
            writer.Write((uint)(Records?.Count ?? 0));
            writer.WriteBytes(bytes);
        }

        /// <summary>
        /// Reads one entry {u16 block length, u16 record length, LZ4 block} and the record it holds; adds the block to
        /// <paramref name="cache"/> when one is given. The same entry layout is used by 0x4A ItemDefinitionReply and the
        /// definitions embedded in other packets. <paramref name="index"/> only names the entry in an error.
        /// </summary>
        public static ItemDefinitionRecord ReadEntry(GamePacketReader reader, ItemDefinitionBlockCache cache = null, int index = 0)
        {
            ushort blockLength = reader.ReadUShort();
            ushort recordLength = reader.ReadUShort();
            byte[] block = reader.ReadBytes(blockLength);
            byte[] bytes;
            try
            {
                bytes = Lz4Block.Decode(block, recordLength);
            }
            catch (System.Exception e) when (e is not InvalidDataException)
            {
                throw new InvalidDataException($"Item definition entry {index}: the LZ4 block is malformed ({e.GetType().Name}).", e);
            }
            var recordReader = new GamePacketReader(bytes);
            var record = new ItemDefinitionRecord();
            record.Read(recordReader);
            if (recordReader.BytesRemaining != 0)
                throw new InvalidDataException($"Item definition entry {index} (id {record.Id}): {recordReader.BytesRemaining} byte(s) left over after the record.");
            cache?.AddDecoded(ItemDefinitionBlockCache.KeyOf(bytes), block);
            return record;
        }

        /// <summary>
        /// Writes one entry {u16 block length, u16 record length, LZ4 block} for <paramref name="record"/>: its captured
        /// block from <paramref name="cache"/> when the record is unchanged, a literal-only block otherwise.
        /// </summary>
        public static void WriteEntry(GamePacketWriter writer, ItemDefinitionRecord record, ItemDefinitionBlockCache cache = null)
        {
            byte[] bytes = record.ToBytes();
            byte[] block = ItemDefinitionBlockCache.BlockFor(bytes, cache);
            if (bytes.Length > ushort.MaxValue || block.Length > ushort.MaxValue)
                throw new InvalidDataException($"Item definition {record.Id}: {bytes.Length} byte(s), block {block.Length}; an entry holds at most {ushort.MaxValue} of each.");
            writer.Write((ushort)block.Length);
            writer.Write((ushort)bytes.Length);
            writer.WriteBytes(block);
        }

        /// <summary>One entry's bytes (as <see cref="WriteEntry"/> writes them; the form ItemDefinitionManager keeps as RawData).</summary>
        public static byte[] EntryBytes(ItemDefinitionRecord record, ItemDefinitionBlockCache cache = null)
            => GamePacketWriter.Build(w => WriteEntry(w, record, cache));
    }
}
