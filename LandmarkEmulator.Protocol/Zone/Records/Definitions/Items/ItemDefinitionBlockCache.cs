// ItemDefinitionBlockCache.cs: the captured LZ4 blocks of the item definitions, keyed by the record they decompress
// to (rewrite step S2, the item definition codec). Plan: docs/refactor-plan.md, "Static data".

using System.Security.Cryptography;

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The LZ4 blocks as the live server sent them, so an unchanged item definition goes out byte for byte as captured.
    ///
    /// <para><b>Why.</b> The live server's LZ4 compressor cannot be reproduced: compressing the 2,885 captured records
    /// again would give other (valid) blocks, and the literal-only blocks this server can make are about twice as
    /// large. So each captured block is kept, keyed by the <b>SHA-256 of the decompressed record</b>: a record whose
    /// bytes are unchanged finds its block (a hit), an edited or new record does not (a miss) and is written as one
    /// literal run (<see cref="Lz4Block.EncodeLiterals"/>), exactly what the server's built items use today.</para>
    ///
    /// <para><b>Where it comes from.</b> <see cref="ItemDefinitionList.Read"/> fills one from the list it reads; one can
    /// also be built from (record, block) pairs with <see cref="Add"/> (the persisted form is the definitions
    /// library's, not this type's). Equal records share one entry, so equal records are written with the same block.
    /// When two equal records come with different blocks the first one is kept (<see cref="Add"/> returns false).</para>
    ///
    /// <para>Not thread-safe while it is being filled; reads of a filled cache may run in parallel. The blocks it
    /// returns are its own arrays: do not modify them.</para>
    /// </summary>
    public sealed class ItemDefinitionBlockCache
    {
        private readonly Dictionary<string, byte[]> blocks = new(StringComparer.Ordinal);
        private readonly List<string> order = new();

        /// <summary>The number of distinct records with a captured block.</summary>
        public int Count => blocks.Count;

        /// <summary>The cache key of a decompressed record: its SHA-256, as upper-case hex.</summary>
        public static string KeyOf(ReadOnlySpan<byte> record) => Convert.ToHexString(SHA256.HashData(record));

        /// <summary>
        /// Adds the captured <paramref name="block"/> of <paramref name="record"/> (the decompressed bytes). The block
        /// must decompress to exactly the record (<see cref="InvalidDataException"/> otherwise). Returns false when the
        /// record already has a block (the first one is kept).
        /// </summary>
        public bool Add(ReadOnlySpan<byte> record, ReadOnlySpan<byte> block)
        {
            byte[] decoded = Lz4Block.Decode(block, record.Length);
            if (!decoded.AsSpan().SequenceEqual(record))
                throw new InvalidDataException("The LZ4 block does not decompress to the record it is cached for.");
            return AddDecoded(KeyOf(record), block.ToArray());
        }

        /// <summary>Adds a block already known to decompress to the record with this key (the list's own read path).</summary>
        internal bool AddDecoded(string key, byte[] block)
        {
            if (!blocks.TryAdd(key, block))
                return false;
            order.Add(key);
            return true;
        }

        /// <summary>Every (key, block) pair, in the order they were added (list order for a cache filled by a read).</summary>
        public IEnumerable<KeyValuePair<string, byte[]>> Entries()
        {
            foreach (string key in order)
                yield return new KeyValuePair<string, byte[]>(key, blocks[key]);
        }

        /// <summary>The captured block of <paramref name="record"/>, when there is one.</summary>
        public bool TryGet(ReadOnlySpan<byte> record, out byte[] block) => blocks.TryGetValue(KeyOf(record), out block);

        /// <summary>
        /// The block to send for <paramref name="record"/>: its captured block on a hit, otherwise (or with no cache)
        /// a literal-only block.
        /// </summary>
        public static byte[] BlockFor(ReadOnlySpan<byte> record, ItemDefinitionBlockCache cache)
            => cache != null && cache.TryGet(record, out byte[] block) ? block : Lz4Block.EncodeLiterals(record);
    }
}
