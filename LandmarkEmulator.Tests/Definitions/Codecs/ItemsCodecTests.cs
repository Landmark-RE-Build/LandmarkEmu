// ItemsCodecTests.cs: the item definition codec (CommandBase 0x4B list, records, LZ4 captured-block cache) against
// the live dump and the S0 goldens (rewrite step S2; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Tests.Definitions.Codecs
{
    /// <summary>
    /// <see cref="ItemDefinitionList"/>, <see cref="ItemDefinitionRecord"/> and <see cref="ItemDefinitionBlockCache"/>:
    /// the live item definition dump (Resources/PacketDumps/44-CommandBase) reads whole and writes back byte for byte,
    /// per packet, per entry and per record, directly and through the definition JSON; the captured blocks are reused
    /// for unchanged records and an edited or new record goes out as the literal-only block the server's built items
    /// use today (proven against the S0 login-list golden, which holds both kinds). Read-only: no game state is touched.
    /// </summary>
    public sealed class ItemsCodecTests
    {
        /// <summary>Items in the live dump.</summary>
        private const int CapturedCount = 2885;

        /// <summary>The dump: u16 opcode 0x1E, u16 sub 0x4B, then the list body this codec covers.</summary>
        private static readonly Lazy<byte[]> DumpFile = new(() =>
            File.ReadAllBytes(PacketDumps.PathOf("44-CommandBase")));

        /// <summary>The list body (after the u16 opcode and the u16 sub).</summary>
        private static byte[] Body => DumpFile.Value.AsSpan(4).ToArray();

        /// <summary>The dump read once (tests do not modify it: they read their own copy where they change things).</summary>
        private static readonly Lazy<ItemDefinitionList> Captured = new(() => ReadList(Body));

        private static ItemDefinitionList ReadList(byte[] body)
        {
            var reader = new GamePacketReader(body);
            var list = new ItemDefinitionList();
            list.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            return list;
        }

        /// <summary>Every entry of a list body as (entry bytes, block, decompressed record), sliced by the framing.</summary>
        private static List<(byte[] Entry, byte[] Block, byte[] Record)> Entries(byte[] body)
        {
            var result = new List<(byte[], byte[], byte[])>();
            uint count = BitConverter.ToUInt32(body, 4);
            int at = 8;
            for (int i = 0; i < count; i++)
            {
                int blockLength = BitConverter.ToUInt16(body, at), recordLength = BitConverter.ToUInt16(body, at + 2);
                byte[] block = body.AsSpan(at + 4, blockLength).ToArray();
                result.Add((body.AsSpan(at, 4 + blockLength).ToArray(), block, Lz4Block.Decode(block, recordLength)));
                at += 4 + blockLength;
            }
            Assert.Equal(body.Length, at);
            return result;
        }

        // ---- the whole packet ------------------------------------------------------------------------------------

        [Fact]
        public void TheLiveDump_ReadsWhole_AndWritesBackByteForByte()
        {
            byte[] file = DumpFile.Value;
            Assert.Equal(new byte[] { 0x1E, 0x00, 0x4B, 0x00 }, file.AsSpan(0, 4).ToArray());   // opcode, sub
            Assert.Equal(282_925, file.Length);
            ItemDefinitionList list = ReadList(Body);
            Assert.Equal(CapturedCount, list.Records.Count);
            Assert.Equal(CapturedCount, list.Records.Select(r => r.Id).Distinct().Count());       // the key is unique
            Assert.Equal(CapturedCount, list.Cache.Count);                                         // no two records are equal
            Assert.Equal(Body, GamePacketWriter.Build(list.Write));
        }

        [Fact]
        public void TheList_ThroughJson_WritesTheSameBytes_WithItsCacheHandedBack()
        {
            ItemDefinitionList list = Captured.Value;
            ItemDefinitionList viaJson = DefinitionJson.RoundTrip(list, DefinitionJson.Options);
            Assert.Null(viaJson.Cache);                               // the cache is not part of the JSON
            viaJson.Cache = list.Cache;
            Assert.Equal(Body, GamePacketWriter.Build(viaJson.Write));
        }

        // ---- per entry and per record ----------------------------------------------------------------------------

        [Fact]
        public void EveryRecord_ReadsFromItsOwnBytes_AndWritesThemBack_DirectlyAndThroughJson()
        {
            ItemDefinitionBlockCache cache = Captured.Value.Cache;
            var failures = new List<string>();
            List<(byte[] Entry, byte[] Block, byte[] Record)> entries = Entries(Body);
            Assert.Equal(CapturedCount, entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                (byte[] entry, byte[] block, byte[] bytes) = entries[i];
                var reader = new GamePacketReader(bytes);
                var record = new ItemDefinitionRecord();
                record.Read(reader);
                string name = $"record {i} (id {record.Id})";
                if (reader.BytesRemaining != 0)
                    failures.Add($"{name}: {reader.BytesRemaining} byte(s) left over");
                else if (!record.ToBytes().AsSpan().SequenceEqual(bytes))
                    failures.Add($"{name}: Write differs from the record bytes");
                else if (!DefinitionJson.RoundTrip(record, DefinitionJson.Options).ToBytes().AsSpan().SequenceEqual(bytes))
                    failures.Add($"{name}: Write after a JSON round trip differs");
                else if (!ItemDefinitionList.EntryBytes(record, cache).AsSpan().SequenceEqual(entry))
                    failures.Add($"{name}: the entry written with the cache differs from the captured entry");
                else if (!cache.TryGet(bytes, out byte[] cached) || !cached.AsSpan().SequenceEqual(block))
                    failures.Add($"{name}: the cache does not hold its captured block");

                var entryReader = new GamePacketReader(entry);
                ItemDefinitionRecord fromEntry = ItemDefinitionList.ReadEntry(entryReader);
                if (entryReader.BytesRemaining != 0 || fromEntry.Id != record.Id)
                    failures.Add($"{name}: ReadEntry did not read exactly the entry");
            }
            Assert.True(failures.Count == 0, string.Join("\n", failures.Take(20)));
        }

        /// <summary>
        /// What the record docs say of the captured data stays true: the wrapper's last fields and the U27 the client
        /// overwrites are 0, the stats list is empty, every string is valid UTF-8 (so plain <c>string</c> fields are
        /// lossless), and no record holds a text key the export lint refuses.
        /// </summary>
        [Fact]
        public void TheCapturedRecords_MatchWhatTheFieldDocsSay()
        {
            List<ItemDefinitionRecord> records = Captured.Value.Records;
            Assert.All(records, r =>
            {
                Assert.Empty(r.Stats);
                Assert.Equal(0u, r.Unknown240);
                Assert.Equal(0u, r.UnknownF8);
                Assert.Equal(0u, r.U27);
                Assert.Equal("", r.U13);
                Assert.Equal("", r.U33);
                Assert.Equal("", r.U34);
                Assert.Equal("", r.U56);
            });
            Assert.Equal(2, records.Count(r => r.GrantAmount != 0));
            Assert.Equal(2, records.Count(r => r.MinStack != 1));
            Assert.Equal(138, records.Sum(r => r.Abilities.Count(a => a.U5)));
            Assert.Equal(36, records.Sum(r => r.Abilities.Count(a => !a.U5)));
            Assert.All(records, r => Assert.True(HasOnlyValidStrings(r), $"record {r.Id} has a string that is not valid UTF-8"));
            string json = DefinitionJson.Serialize(records[0], DefinitionJson.Options);
            Assert.False(json.Contains("\"name\"", StringComparison.Ordinal));
            Assert.False(json.Contains("\"description\"", StringComparison.Ordinal));
            Assert.Contains("\"nameId\"", json);
        }

        /// <summary>No string field holds U+FFFD, the character the reader puts where the bytes were not valid UTF-8.</summary>
        private static bool HasOnlyValidStrings(ItemDefinitionRecord r)
        {
            IEnumerable<string> strings = new[] { r.ModelFile, r.U13, r.TintAlias, r.U33, r.U34, r.SecondaryModelFile, r.U56, r.SecondaryTintAlias }
                .Concat(r.Abilities.SelectMany(a => new[] { a.Input, a.Category }));
            return strings.All(s => !s.Contains('�'));
        }

        // ---- the captured-block cache ----------------------------------------------------------------------------

        [Fact]
        public void WithoutACache_EveryRecordGoesOutAsALiteralBlock_ThatReadsBackTheSame()
        {
            ItemDefinitionList captured = Captured.Value;
            var list = new ItemDefinitionList { Records = captured.Records.Take(50).ToList() };
            byte[] body = GamePacketWriter.Build(list.Write);
            List<(byte[] Entry, byte[] Block, byte[] Record)> entries = Entries(body);
            Assert.Equal(50, entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                Assert.Equal(Lz4Block.EncodeLiterals(entries[i].Record), entries[i].Block);
                Assert.Equal(list.Records[i].ToBytes(), entries[i].Record);
            }
            ItemDefinitionList again = ReadList(body);
            Assert.Equal(body, GamePacketWriter.Build(again.Write));   // its own (literal) blocks are now its cache
        }

        [Fact]
        public void AnEditedRecord_GoesOutAsALiteralBlock_ThatDecodesToTheEdit_TheOthersKeepTheirCapturedBlocks()
        {
            ItemDefinitionList read = ReadList(Body);   // its own copy: the record is changed below
            List<(byte[] Entry, byte[] Block, byte[] Record)> captured = Entries(Body);
            ItemDefinitionRecord edited = read.Records[0];
            edited.MaxStack += 1;
            byte[] editedBytes = edited.ToBytes();
            Assert.False(read.Cache.TryGet(editedBytes, out _));

            List<(byte[] Entry, byte[] Block, byte[] Record)> written = Entries(GamePacketWriter.Build(read.Write));
            Assert.Equal(Lz4Block.EncodeLiterals(editedBytes), written[0].Block);
            Assert.Equal(editedBytes, written[0].Record);
            Assert.Equal(edited.MaxStack, ItemDefinitionRecord.FromBytes(written[0].Record).MaxStack);
            for (int i = 1; i < written.Count; i++)
                Assert.Equal(captured[i].Entry, written[i].Entry);
        }

        [Fact]
        public void TheCacheKey_IsTheDecompressedRecord_SoEqualRecordsShareOneBlock()
        {
            ItemDefinitionList captured = Captured.Value;
            byte[] bytes = captured.Records[7].ToBytes();
            var twice = new ItemDefinitionList
            {
                Records = { ItemDefinitionRecord.FromBytes(bytes), ItemDefinitionRecord.FromBytes(bytes) },
                Cache = captured.Cache,
            };
            List<(byte[] Entry, byte[] Block, byte[] Record)> entries = Entries(GamePacketWriter.Build(twice.Write));
            Assert.True(captured.Cache.TryGet(bytes, out byte[] block));
            Assert.Equal(block, entries[0].Block);
            Assert.Equal(block, entries[1].Block);
            Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)), ItemDefinitionBlockCache.KeyOf(bytes));

            // Built from pairs: a second block for the same record is refused (the first stays), a wrong one throws.
            var cache = new ItemDefinitionBlockCache();
            Assert.True(cache.Add(bytes, block));
            Assert.False(cache.Add(bytes, Lz4Block.EncodeLiterals(bytes)));
            Assert.True(cache.TryGet(bytes, out byte[] kept));
            Assert.Equal(block, kept);
            Assert.Equal(1, cache.Count);
            Assert.Equal(new[] { ItemDefinitionBlockCache.KeyOf(bytes) }, cache.Entries().Select(e => e.Key).ToArray());
            byte[] other = captured.Records[8].ToBytes();
            Assert.Throws<InvalidDataException>(() => cache.Add(bytes, Lz4Block.EncodeLiterals(other)));
        }

        // ---- against the S0 goldens ------------------------------------------------------------------------------

        /// <summary>The S0 login-list golden: the CommandBase 0x4B body as sent (u16 sub 0x4B, then the list body).</summary>
        private static byte[] LoginListGolden()
        {
            string path = Path.Combine(Golden.Folder, "Definitions", "ItemDefinitions", "LoginList.hex");
            byte[] packet = Golden.ParseBlocks(File.ReadAllText(path), path, packets: false)[0];
            Assert.Equal(new byte[] { 0x4B, 0x00 }, packet.AsSpan(0, 2).ToArray());
            return packet.AsSpan(2).ToArray();
        }

        /// <summary>
        /// The login list the server sends today (the dump's items, then the ones the server makes) reads
        /// whole; written with a cache filled from the <b>dump only</b>, the dump's records hit and every built record
        /// misses, and the result is the golden byte for byte: a miss is exactly the builder's literal-only block.
        /// </summary>
        [Fact]
        public void TheLoginListGolden_ReadsWhole_AndAMissWritesTheBuildersLiteralBlock()
        {
            byte[] golden = LoginListGolden();
            ItemDefinitionList login = ReadList(golden);
            Assert.True(login.Records.Count > CapturedCount);
            Assert.Equal(login.Records.Count, login.Records.Select(r => r.Id).Distinct().Count());

            ItemDefinitionBlockCache dumpOnly = Captured.Value.Cache;
            int hits = login.Records.Count(r => dumpOnly.TryGet(r.ToBytes(), out _));
            Assert.Equal(CapturedCount, hits);
            Assert.True(login.Records.Skip(CapturedCount).All(r => !dumpOnly.TryGet(r.ToBytes(), out _)));

            var rebuilt = new ItemDefinitionList { Records = login.Records, Cache = dumpOnly };
            Assert.Equal(golden, GamePacketWriter.Build(rebuilt.Write));
        }

        /// <summary>
        /// The fields the server reads today (S0 golden ParsedDefinitions.txt, ItemDefinitionManager.Parse) are the
        /// named fields of the full record: a cross-check of the names against the current loader, for every item of the
        /// login list (captured and built).
        /// </summary>
        [Fact]
        public void TheNamedFields_AreWhatTheCurrentLoaderReads()
        {
            Dictionary<uint, JsonElement> parsed = ParsedDefinitions();
            List<ItemDefinitionRecord> records = ReadList(LoginListGolden()).Records;
            Assert.Equal(parsed.Count, records.Count);
            var failures = new List<string>();
            foreach (ItemDefinitionRecord r in records)
            {
                if (!parsed.TryGetValue(r.Id, out JsonElement p))
                {
                    failures.Add($"{r.Id}: not in the golden");
                    continue;
                }
                var expected = new Dictionary<string, object>
                {
                    ["NameId"] = r.NameId, ["DescriptionId"] = r.DescriptionId, ["ImageSetId"] = r.ImageSetId,
                    ["EquipSlotId"] = r.EquipSlotId, ["MaxStack"] = r.MaxStack, ["ModelFile"] = r.ModelFile,
                    ["TintAlias"] = r.TintAlias, ["PropId"] = r.PropId, ["DurabilitySet"] = r.DurabilitySetId,
                    ["Quality"] = r.Quality, ["AmbientEffect"] = r.AmbientEffectId, ["TypeId"] = r.TypeId,
                    ["GrantId"] = r.GrantId, ["GrantAmount"] = r.GrantAmount, ["SecondaryModelFile"] = r.SecondaryModelFile,
                    ["SecondaryTintAlias"] = r.SecondaryTintAlias, ["NoTrade"] = (r.Flags0 & 0x80) != 0,
                    ["UniqueEquip"] = (r.Flags2 & 0x80) != 0,
                    ["AutoResupplyAllowed"] = r.U29 > 0 && r.U8 > 0 && r.U28 > 0 && r.MaxStack > 1,
                    ["Categories"] = string.Join(",", r.Categories), ["InputSystems"] = string.Join(",", r.InputSystems),
                    ["Abilities"] = string.Join(";", r.Abilities.Select(a => $"{a.AbilityId}/{a.Type}/{a.Input}/{a.Category}")),
                };
                foreach ((string field, object value) in expected)
                {
                    string want = Text(p.GetProperty(field), field);
                    string got = value is bool b ? (b ? "true" : "false") : Convert.ToString(value, CultureInfo.InvariantCulture);
                    if (want != got)
                        failures.Add($"{r.Id}.{field}: golden {want}, record {got}");
                }
            }
            Assert.True(failures.Count == 0, string.Join("\n", failures.Take(20)));
        }

        /// <summary>A golden value in the form the test compares (lists joined, abilities as id/type/input/category).</summary>
        private static string Text(JsonElement value, string field) => field switch
        {
            "Categories" or "InputSystems" => string.Join(",", value.EnumerateArray().Select(v => v.GetUInt32())),
            "Abilities" => string.Join(";", value.EnumerateArray().Select(a =>
                $"{a.GetProperty("AbilityId").GetUInt32()}/{a.GetProperty("Type").GetUInt32()}/{a.GetProperty("Input").GetString()}/{a.GetProperty("Category").GetString()}")),
            _ => value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => value.GetRawText(),
            },
        };

        /// <summary>The S0 golden ParsedDefinitions.txt: one <c>"id": {...}</c> line per item.</summary>
        private static Dictionary<uint, JsonElement> ParsedDefinitions()
        {
            string path = Path.Combine(Golden.Folder, "Definitions", "ItemDefinitions", "ParsedDefinitions.txt");
            var result = new Dictionary<uint, JsonElement>();
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();
                if (!line.StartsWith('"'))
                    continue;
                int split = line.IndexOf("\": ", StringComparison.Ordinal);
                uint id = uint.Parse(line.AsSpan(1, split - 1), CultureInfo.InvariantCulture);
                string json = line[(split + 3)..].TrimEnd(',');
                result.Add(id, JsonDocument.Parse(json).RootElement.Clone());
            }
            return result;
        }

        // ---- strictness ------------------------------------------------------------------------------------------

        [Fact]
        public void AShortOrOverlongRecord_OrAWrongSize_Throws()
        {
            byte[] bytes = Captured.Value.Records[0].ToBytes();
            // A truncated record throws from the reader (no silent default).
            ThrowsSomething(() => ItemDefinitionRecord.FromBytes(bytes.AsSpan(0, bytes.Length - 1).ToArray()));
            // A record with a byte left over is refused.
            Assert.Throws<InvalidDataException>(() => ItemDefinitionRecord.FromBytes(bytes.Concat(new byte[] { 0 }).ToArray()));

            // An entry whose record has a byte left over (a literal block of record + 1 byte) is refused.
            byte[] longer = bytes.Concat(new byte[] { 0 }).ToArray();
            byte[] entry = GamePacketWriter.Build(w =>
            {
                byte[] block = Lz4Block.EncodeLiterals(longer);
                w.Write((ushort)block.Length);
                w.Write((ushort)longer.Length);
                w.WriteBytes(block);
            });
            Assert.Throws<InvalidDataException>(() => ItemDefinitionList.ReadEntry(new GamePacketReader(entry)));

            // The list's size must be the bytes after it: one too many, one too few, more than the body holds.
            byte[] body = GamePacketWriter.Build(new ItemDefinitionList { Records = { Captured.Value.Records[0] } }.Write);
            foreach (int delta in new[] { 1, -1, 1000 })
            {
                byte[] wrong = body.ToArray();
                BitConverter.TryWriteBytes(wrong.AsSpan(0, 4), BitConverter.ToUInt32(body, 0) + (uint)delta);
                Assert.Throws<InvalidDataException>(() => ReadList(wrong));
            }
            // A short body (the last entry cut) throws.
            ThrowsSomething(() => ReadList(body.AsSpan(0, body.Length - 3).ToArray()));
        }

        /// <summary>The action throws (any exception: the reader's own for a short buffer differs by where it runs out).</summary>
        private static void ThrowsSomething(Action action)
        {
            try
            {
                action();
            }
            catch (Exception)
            {
                return;
            }
            Assert.Fail("Nothing was thrown.");
        }

        // ---- the stat entry (empty in every captured record; synthetic values) -----------------------------------

        [Fact]
        public void AStatEntry_CarriesItsTwoValuesOnlyForType0And1()
        {
            foreach ((byte type, int length) in new (byte, int)[] { (0, 21), (1, 21), (2, 13), (0xFF, 13) })
            {
                var stat = new ItemDefinitionStat { Key = 5, StatId = 7, Type = type, Base = type < 2 ? 0x3F800000u : 0, Modifier = type < 2 ? 3u : 0, Unknown10 = 9 };
                byte[] bytes = GamePacketWriter.Build(stat.Write);
                Assert.Equal(length, bytes.Length);
                var reader = new GamePacketReader(bytes);
                var back = new ItemDefinitionStat();
                back.Read(reader);
                Assert.Equal(0u, reader.BytesRemaining);
                Assert.Equal(bytes, GamePacketWriter.Build(back.Write));
                Assert.Equal(bytes, GamePacketWriter.Build(DefinitionJson.RoundTrip(back, DefinitionJson.Options).Write));
            }

            // A record carrying stats writes and reads them back (the shape the client reads at +0x248).
            ItemDefinitionRecord record = ItemDefinitionRecord.FromBytes(Captured.Value.Records[0].ToBytes());
            record.Stats.Add(new ItemDefinitionStat { Key = 1, StatId = 2, Type = 1, Base = 0x40000000u, Modifier = 0, Unknown10 = 0 });
            record.Stats.Add(new ItemDefinitionStat { Key = 2, StatId = 3, Type = 4, Unknown10 = 1 });
            byte[] withStats = record.ToBytes();
            Assert.Equal(withStats, ItemDefinitionRecord.FromBytes(withStats).ToBytes());
            Assert.Equal(2, ItemDefinitionRecord.FromBytes(withStats).Stats.Count);
        }
    }
}
