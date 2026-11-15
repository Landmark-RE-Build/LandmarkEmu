// ItemBlockCacheFile.cs: items/captured.lz4.bin, the LZ4 blocks of the captured item definitions as the live server
// sent them, kept beside the JSON (rewrite step S3; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The file form of an <see cref="ItemDefinitionBlockCache"/>: the captured item definition entries back to back,
    /// each exactly as in the 0x4B list, <c>{u16 block length, u16 record length, LZ4 block}</c>, in list order; nothing
    /// before, between or after them.
    ///
    /// <para><b>Why a file beside the JSON.</b> The live server's LZ4 compressor cannot be reproduced, so a record
    /// written from JSON finds its captured block here by the record's bytes (the cache key is the SHA-256 of the
    /// decompressed record) and goes out byte for byte as captured. An edited or new record has no block here and goes
    /// out as a literal-only block. The JSON stays the data; this file only saves bandwidth and keeps the captured
    /// bytes. A block that does not decompress to its stated length, or a cut-off entry, makes the file unreadable
    /// (<see cref="DefinitionException"/>).</para>
    /// </summary>
    public static class ItemBlockCacheFile
    {
        /// <summary>The file, relative to the definitions root.</summary>
        public const string FileName = "items/captured.lz4.bin";

        /// <summary>The cache held by a file's bytes.</summary>
        public static ItemDefinitionBlockCache Read(byte[] bytes, string path = FileName)
        {
            var cache = new ItemDefinitionBlockCache();
            var reader = new GamePacketReader(bytes);
            int index = 0;
            try
            {
                while (reader.BytesRemaining > 0)
                    ItemDefinitionList.ReadEntry(reader, cache, index++);
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or ArgumentException)
            {
                throw new DefinitionException($"{path}: entry {index - 1} is not a valid item definition entry: {e.Message}", e);
            }
            return cache;
        }

        /// <summary>The cache of the definitions folder <paramref name="root"/>, or null when it has no such file.</summary>
        public static ItemDefinitionBlockCache ReadFrom(string root)
        {
            string path = System.IO.Path.Combine(root, FileName);
            return File.Exists(path) ? Read(File.ReadAllBytes(path), path) : null;
        }

        /// <summary>
        /// The file for these records and their captured blocks: one entry per record that has a block in
        /// <paramref name="cache"/>, in record order (a record without one is skipped, as is a repeat of a record already
        /// written).
        /// </summary>
        public static byte[] Write(IEnumerable<ItemDefinitionRecord> records, ItemDefinitionBlockCache cache)
        {
            var writer = new GamePacketWriter();
            var written = new HashSet<string>(StringComparer.Ordinal);
            foreach (ItemDefinitionRecord record in records)
            {
                byte[] bytes = record.ToBytes();
                if (cache.TryGet(bytes, out _) && written.Add(ItemDefinitionBlockCache.KeyOf(bytes)))
                    ItemDefinitionList.WriteEntry(writer, record, cache);
            }
            return writer.ToArray();
        }
    }
}
