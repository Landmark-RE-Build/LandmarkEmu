// ReferenceDataCodecTests.cs: round-trip proof of the ReferenceData codecs (rewrite step S2, the definition codecs;
// docs/refactor-plan.md, "Static data"): item categories, item classes and the opaque profile body.

namespace LandmarkEmulator.Tests.Definitions.Codecs
{
    /// <summary>
    /// The ReferenceData 0x2F codecs read the bodies the login sends and write them back byte for byte: the whole body,
    /// every record on its own, and both again after a trip through the definition JSON. The bodies come from the
    /// shipped captures (<c>Resources/PacketDumps</c>, copied next to the test assembly) and, for the item classes, the
    /// literal the login sends; the S0 goldens of the same bodies are compared read-only.
    /// </summary>
    public sealed class ReferenceDataCodecTests
    {
        /// <summary>The ItemClassDefinitions body the login sends (WorldSession's reference-data step): an empty list.</summary>
        private static readonly byte[] ItemClassesAsSent = { 0x00, 0x00, 0x00, 0x00 };

        private static byte[] Dump(string name)
            => File.ReadAllBytes(PacketDumps.PathOf(name));

        /// <summary>A ReferenceData capture's body: the file after its u16 opcode 0x2F and u16 sub (the bytes the login
        /// sends), after checking that header.</summary>
        private static byte[] Body(string name, ushort sub)
        {
            byte[] file = Dump(name);
            Assert.Equal(0x002F, BitConverter.ToUInt16(file, 0));
            Assert.Equal(sub, BitConverter.ToUInt16(file, 2));
            return file.AsSpan(4).ToArray();
        }

        /// <summary>A golden .hex file's bytes, read only (never recorded from here).</summary>
        private static byte[] GoldenBytes(string name)
        {
            string path = Path.Combine(Golden.Folder, "Definitions", "ReferenceData", name + ".hex");
            return Golden.ParseBlocks(File.ReadAllText(path), path, packets: false)[0];
        }

        private static T ReadAll<T>(byte[] body) where T : IZoneRecord, new()
        {
            var reader = new GamePacketReader(body);
            var record = new T();
            record.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            return record;
        }

        private static byte[] Write(IZoneRecord record) => GamePacketWriter.Build(record.Write);

        /// <summary>Reads <paramref name="count"/> records from <paramref name="reader"/>, each with the bytes it was
        /// read from, then checks each one alone: Read(bytes) leaves nothing over and writes the bytes back, directly and
        /// after a JSON round trip. <paramref name="label"/> names a record in a failure.</summary>
        private static List<T> ReadEach<T>(GamePacketReader reader, byte[] body, string list, Func<T, string> label)
            where T : IZoneRecord, new()
        {
            uint count = reader.ReadUInt();
            var records = new List<T>();
            for (int i = 0; i < count; i++)
            {
                int start = (int)(reader.TotalBytes - reader.BytesRemaining);
                var record = new T();
                record.Read(reader);
                byte[] bytes = body.AsSpan(start, (int)(reader.TotalBytes - reader.BytesRemaining) - start).ToArray();

                T alone = ReadAll<T>(bytes);
                string name = $"{list} {i} ({label(alone)})";
                Assert.True(bytes.AsSpan().SequenceEqual(Write(alone)), $"{name}: Write(Read(bytes)) differs");
                Assert.True(bytes.AsSpan().SequenceEqual(Write(DefinitionJson.RoundTrip(alone))),
                    $"{name}: differs after a JSON round trip");
                records.Add(record);
            }
            return records;
        }

        // ---- item categories (sub 2) ----------------------------------------------------------------------------

        [Fact]
        public void ItemCategories_TheCapturedBody_ReadsToTheLastByte_AndWritesBackIdentically()
        {
            byte[] body = Body("39-ReferenceDataItemCategoryDefinitions", 2);
            ItemCategoryList list = ReadAll<ItemCategoryList>(body);

            Assert.Equal(158, list.Categories.Count);
            Assert.Equal(52, list.Groups.Count);
            Assert.Equal(158, list.GroupLinks.Count);
            Assert.Equal(body, Write(list));
            Assert.Equal(body, Write(DefinitionJson.RoundTrip(list)));
            Assert.Equal(GoldenBytes("ItemCategories"), Write(list));     // the body the S0 golden pins as sent
        }

        [Fact]
        public void ItemCategories_EveryRecord_RoundTripsOnItsOwn_DirectlyAndThroughJson()
        {
            byte[] body = Body("39-ReferenceDataItemCategoryDefinitions", 2);
            var reader = new GamePacketReader(body);
            List<ItemCategoryDefinition> categories = ReadEach<ItemCategoryDefinition>(reader, body, "category", c => $"id {c.Id}");
            List<ItemCategoryGroupDefinition> groups = ReadEach<ItemCategoryGroupDefinition>(reader, body, "group", g => $"id {g.Id}");
            List<ItemCategoryGroupLink> links = ReadEach<ItemCategoryGroupLink>(reader, body, "link", l => $"group {l.GroupId}, category {l.CategoryId}");
            Assert.Equal(0u, reader.BytesRemaining);

            Assert.Equal((158, 52, 158), (categories.Count, groups.Count, links.Count));
            // Fixed-size entries: 4 + 158 × 25, then 4 + 52 × 30, then 4 + 158 × 8.
            Assert.Equal(4 + 158 * 25 + 4 + 52 * 30 + 4 + 158 * 8, body.Length);
        }

        [Fact]
        public void ItemCategories_KeysAreUnique_AndTheCapturedValuesAreWhatTheRecordDocsSay()
        {
            ItemCategoryList list = ReadAll<ItemCategoryList>(Body("39-ReferenceDataItemCategoryDefinitions", 2));

            Assert.Equal(list.Categories.Count, list.Categories.Select(c => c.Id).Distinct().Count());
            Assert.Equal(list.Groups.Count, list.Groups.Select(g => g.Id).Distinct().Count());
            Assert.All(list.Categories, c => Assert.Equal(c.Key, c.Id));
            Assert.All(list.Groups, g => Assert.Equal(g.Key, g.Id));
            Assert.Equal(new uint[] { 37, 164 }, list.Categories.Where(c => c.GroupId == 0).Select(c => c.Id).ToArray());
            Assert.All(list.Groups, g => Assert.Equal(0u, g.LootPinataId));
            Assert.All(list.Groups, g => Assert.False(g.IsMaterialGroup));
            // The links are (group, category) for every category, in the category order.
            Assert.Equal(list.Categories.Select(c => (c.GroupId, c.Id)), list.GroupLinks.Select(l => (l.GroupId, l.CategoryId)));
        }

        [Fact]
        public void ItemCategories_TheFlags_AreOnlyEverZeroOrOne_SoReadingThemAsBoolLosesNothing()
        {
            byte[] body = Body("39-ReferenceDataItemCategoryDefinitions", 2);
            int categories = BitConverter.ToInt32(body, 0);
            for (int i = 0; i < categories; i++)
                Assert.InRange(body[4 + i * 25 + 24], (byte)0, (byte)1);                       // Active
            int groupsAt = 4 + categories * 25;
            int groups = BitConverter.ToInt32(body, groupsAt);
            for (int i = 0; i < groups; i++)
            {
                int at = groupsAt + 4 + i * 30;
                Assert.InRange(body[at + 20], (byte)0, (byte)1);                               // Active
                Assert.InRange(body[at + 25], (byte)0, (byte)1);                               // IsMaterialGroup
            }
        }

        [Fact]
        public void ItemCategories_AShortOrForgedBody_IsRefused()
        {
            byte[] body = Body("39-ReferenceDataItemCategoryDefinitions", 2);
            // One byte short: the link list's count no longer fits the bytes left.
            Assert.Throws<EndOfStreamException>(() =>
                new ItemCategoryList().Read(new GamePacketReader(body.AsSpan(0, body.Length - 1).ToArray())));
            // A count larger than the body can hold is refused before anything is read or allocated.
            byte[] forged = (byte[])body.Clone();
            BitConverter.GetBytes(uint.MaxValue).CopyTo(forged, 0);
            Assert.Throws<EndOfStreamException>(() => new ItemCategoryList().Read(new GamePacketReader(forged)));
        }

        // ---- item classes (sub 1) -------------------------------------------------------------------------------

        [Fact]
        public void ItemClasses_TheEmptyListAsSent_RoundTrips()
        {
            ItemClassList list = ReadAll<ItemClassList>(ItemClassesAsSent);
            Assert.Empty(list.Classes);
            Assert.Equal(ItemClassesAsSent, Write(list));
            Assert.Equal(ItemClassesAsSent, Write(DefinitionJson.RoundTrip(list)));
            Assert.Equal(ItemClassesAsSent, Write(new ItemClassList()));
        }

        [Fact]
        public void ItemClasses_Entries_RoundTrip_DirectlyAndThroughJson()
        {
            // No capture has entries; a synthetic body with two proves the framing (u32 count, 32-byte entries).
            byte[] body = GamePacketWriter.Build(w =>
            {
                w.Write(2u);
                for (uint e = 1; e <= 2; e++)
                    for (uint f = 0; f < 8; f++)
                        w.Write(e * 0x01000000u + f * 0x00010001u + (f == 7 ? 0x80000000u : 0u));
            });
            Assert.Equal(4 + 2 * 32, body.Length);
            ItemClassList list = ReadAll<ItemClassList>(body);
            Assert.Equal(2, list.Classes.Count);
            Assert.Equal(0x01010001u, list.Classes[0].Id);
            Assert.Equal(0x81070007u, list.Classes[0].Unknown1C);
            Assert.Equal(body, Write(list));
            Assert.Equal(body, Write(DefinitionJson.RoundTrip(list)));

            var reader = new GamePacketReader(body);
            ReadEach<ItemClassDefinition>(reader, body, "class", c => $"id {c.Id}");
            Assert.Equal(0u, reader.BytesRemaining);
        }

        [Fact]
        public void ItemClasses_AShortOrForgedBody_IsRefused()
        {
            Assert.Throws<EndOfStreamException>(() => new ItemClassList().Read(new GamePacketReader(new byte[] { 1, 0, 0, 0 })));
            Assert.Throws<EndOfStreamException>(() =>
                new ItemClassList().Read(new GamePacketReader(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0, 0, 0, 0 })));
        }

        // ---- profile definitions (sub 3, opaque) ----------------------------------------------------------------

        [Fact]
        public void ProfileDefinitions_TheCapturedBody_IsKeptWhole_AndWritesBackIdentically()
        {
            byte[] body = Body("41-ReferenceDataProfileDefinitions", 3);
            ProfileDefinitionsBody profiles = ReadAll<ProfileDefinitionsBody>(body);

            Assert.Equal(218u, profiles.Count);
            Assert.Equal(body.Length - 4, profiles.RawRecords.Length);
            Assert.Equal(body, Write(profiles));
            Assert.Equal(body, Write(DefinitionJson.RoundTrip(profiles)));
            Assert.Equal(GoldenBytes("ProfileDefinitions"), Write(profiles));  // the body the S0 golden pins as sent
            Assert.Equal(new byte[] { 0, 0, 0, 0 }, Write(new ProfileDefinitionsBody()));
        }

        [Fact]
        public void ProfileDefinitions_AShortBody_IsRefused()
        {
            // Too short for the u32 count. The exception type is the shared reader's (it has no bounds check of its
            // own for fixed-size reads), so only "it throws" is pinned here.
            bool threw = false;
            try
            {
                new ProfileDefinitionsBody().Read(new GamePacketReader(new byte[] { 0xDA, 0 }));
            }
            catch (Exception)
            {
                threw = true;
            }
            Assert.True(threw, "a 2-byte profile body was read without an error");
        }
    }
}
