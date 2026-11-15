namespace LandmarkEmulator.Tests.Definitions.Library
{
    /// <summary>
    /// The definitions library's kinds, files, sets and hashes (rewrite step S1): kinds found by their attribute, the
    /// file envelope written in one layout and read strictly, sets that keep file order and refuse duplicate keys, and
    /// the content hash that ignores layout and remarks but not data. Also the codec-test pattern the definition wire
    /// records follow (dump → Read → Write == dump, nothing left over, the same through JSON).
    /// </summary>
    public sealed class DefinitionFileTests
    {
        private static readonly DefinitionKinds Kinds = DefinitionKinds.Of(typeof(TestItem), typeof(TestNamed), typeof(TestFloats), typeof(TestWireKind));
        private static DefinitionKindInfo Items => Kinds.Get("test-items");

        private static TestItem Item(uint id, string model = "m") => new() { Id = id, Model = model };

        // ---- kinds ----------------------------------------------------------------------------------------------

        [Fact]
        public void Kinds_AreFoundByTheirAttribute_OnTheEntryOrOnADeclaringClass()
        {
            Assert.Equal(new[] { "test-floats", "test-items", "test-named", "test-wire" }, Kinds.Select(k => k.Kind).ToArray());
            DefinitionKindInfo wire = Kinds.Get("test-wire");
            Assert.Equal(typeof(TestWireRecord), wire.EntryType);
            Assert.Equal(typeof(TestWireKind), wire.DeclaringType);
            Assert.Same(wire, Kinds.Get<TestWireRecord>());
            Assert.Equal(2, Kinds.Get<TestNamed>().Schema);
            Assert.Equal(OrderMode.Free, Kinds.Get<TestNamed>().Order);
            Assert.Null(Kinds.Find("nothing"));
            Assert.Throws<DefinitionException>(() => Kinds.Get("nothing"));
            Assert.Throws<DefinitionException>(() => Kinds.Get(typeof(TestAbility)));
            // A type without the attribute is skipped.
            Assert.Equal(0, DefinitionKinds.Of(typeof(TestAbility)).Count);
        }

        [Fact]
        public void TheDefinitionsProject_ScansCleanly()
            => Assert.True(DefinitionKinds.Default.Count >= 0);

        [Theory]
        [InlineData(typeof(TestBadKindId), "kebab-case")]
        [InlineData(typeof(TestNoKey), "no key")]
        [InlineData(typeof(TestWrongKey), "not a public readable property")]
        public void ABadKindDeclaration_IsRefused(Type type, string reason)
            => Assert.Contains(reason, Assert.Throws<DefinitionException>(() => DefinitionKinds.Of(type)).Message);

        [Fact]
        public void AKindIdOrEntryTypeDeclaredTwice_IsRefused()
            => Assert.Contains("declared twice", Assert.Throws<DefinitionException>(() => DefinitionKinds.Of(typeof(TestItem), typeof(TestDuplicateKind))).Message);

        [Fact]
        public void Keys_ComeFromTheKeyProperty_OrFromIDefinition()
        {
            Assert.Equal("3040", Items.KeyOf(Item(3040)));
            Assert.Equal("herbalist", Kinds.Get<TestNamed>().KeyOf(new TestNamed { Name = "herbalist" }));
            Assert.Throws<DefinitionException>(() => Kinds.Get<TestNamed>().KeyOf(new TestNamed { Name = "" }));
        }

        // ---- sets -----------------------------------------------------------------------------------------------

        [Fact]
        public void ASet_KeepsFileOrder_AndLooksUpByKey()
        {
            var set = new DefinitionSet<TestItem>(Items, new[] { Item(30), Item(10), Item(20) });
            Assert.Equal(new uint[] { 30, 10, 20 }, set.InOrder.Select(i => i.Id).ToArray());   // never re-sorted
            Assert.Equal(new uint[] { 30, 10, 20 }, set.Select(i => i.Id).ToArray());
            Assert.Equal(new[] { "30", "10", "20" }, set.Keys.ToArray());
            Assert.Equal(3, set.Count);
            Assert.Equal(10u, set.Get(10).Id);
            Assert.Equal(20u, set.Get("20").Id);
            Assert.Equal(20u, set[2].Id);
            Assert.Equal(1, set.IndexOf("10"));
            Assert.True(set.TryGet(30, out TestItem found) && found.Id == 30);
            Assert.False(set.TryGet(99, out _));
            Assert.False(set.Contains("99"));
            Assert.Null(set.Find("99"));
            Assert.Contains("test-items", Assert.Throws<KeyNotFoundException>(() => set.Get(99)).Message);
            Assert.Equal(1, set.Version);
            Assert.Equal(JsonValueKind.Object, set.Envelope.ValueKind);
        }

        [Fact]
        public void ASet_RefusesDuplicateKeys_AndForeignEntries()
        {
            DefinitionException e = Assert.Throws<DefinitionException>(() => new DefinitionSet<TestItem>(Items, new[] { Item(1), Item(2), Item(1) }));
            Assert.Contains("'1' (entries 0 and 2)", e.Message);
            Assert.Throws<DefinitionException>(() => DefinitionSet.Create(Items, new object[] { Item(1), new TestAbility() }));
            Assert.Throws<DefinitionException>(() => DefinitionSet.Create(Items, new object[] { null }));
            Assert.Throws<DefinitionException>(() => new DefinitionSet<TestNamed>(Items, Array.Empty<TestNamed>()));
        }

        [Fact]
        public void ASet_MadeFromUntypedEntries_IsTyped()
        {
            DefinitionSet set = DefinitionSet.Create(Items, new object[] { Item(5) }, version: 7);
            var typed = Assert.IsType<DefinitionSet<TestItem>>(set);
            Assert.Equal(5u, typed.Get(5).Id);
            Assert.Equal(7, set.Version);
        }

        // ---- hashes ---------------------------------------------------------------------------------------------

        [Fact]
        public void TheKindHash_IsTheSha256OfTheCanonicalDocument()
        {
            var set = new DefinitionSet<TestNamed>(Kinds.Get<TestNamed>(), new[] { new TestNamed { Name = "b", Value = 2 }, new TestNamed { Name = "a", Value = 1 } });
            // Written out by hand: sorted keys, entries in order, no whitespace.
            string canonical = "{\"entries\":[{\"name\":\"b\",\"value\":2},{\"name\":\"a\",\"value\":1}],\"envelope\":{},\"kind\":\"test-named\",\"schemaVersion\":2}";
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant(), set.Hash);
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("{\"name\":\"b\",\"value\":2}"))).ToLowerInvariant(),
                DefinitionJson.EntryHash(set.Get("b"), set.Kind));
        }

        [Fact]
        public void TheKindHash_ChangesWithValuesOrderAndEnvelope_Only()
        {
            string Hash(JsonElement envelope, params TestItem[] items) => new DefinitionSet<TestItem>(Items, items, envelope).Hash;
            string baseline = Hash(default, Item(1), Item(2));
            Assert.Equal(baseline, Hash(default, Item(1), Item(2)));
            Assert.Equal(baseline, Hash(DefinitionJson.EmptyObject, Item(1), Item(2)));
            Assert.NotEqual(baseline, Hash(default, Item(2), Item(1)));
            Assert.NotEqual(baseline, Hash(default, Item(1), Item(2, "other")));
            Assert.NotEqual(baseline, Hash(DefinitionJson.EnvelopeOf(new TestEnvelope { Flag = 1 }), Item(1), Item(2)));
        }

        // ---- files ----------------------------------------------------------------------------------------------

        private static DefinitionFile SampleFile() => new()
        {
            SchemaRef = "../schemas/test-items.schema.json",
            Kind = "test-items",
            SchemaVersion = 1,
            Meta = new DefinitionMeta { Source = "synthetic", Provenance = "[W] test data" },
            Envelope = DefinitionJson.EnvelopeOf(new TestEnvelope { CapturedGuid = 0x91062072AE1B564B, Flag = 1 }),
            Entries = new object[]
            {
                new TestItem { Id = 2, Model = "b", Scale = 0.5f, Abilities = { new TestAbility { Id = 7, Name = "x" } } },
                new TestItem { Id = 1, Model = "aé" },
            },
        };

        [Fact]
        public void AFile_IsWrittenInOneLayout()
        {
            string text = Encoding.UTF8.GetString(DefinitionJson.WriteFile(SampleFile(), Items));
            string entry2 = "{\"id\":2,\"model\":\"b\",\"guid\":\"0\",\"signed\":\"0\",\"scale\":0.5,\"weight\":0,\"blob\":null,\"raw\":\"\",\"position\":[0,0,0],"
                + "\"rotation\":[0,0,0,0],\"behaviour\":\"Stationary\",\"optional\":null,\"abilities\":[{\"id\":7,\"name\":\"x\"}],\"notes\":null}";
            string entry1 = "{\"id\":1,\"model\":\"aé\",\"guid\":\"0\",\"signed\":\"0\",\"scale\":0,\"weight\":0,\"blob\":null,\"raw\":\"\",\"position\":[0,0,0],"
                + "\"rotation\":[0,0,0,0],\"behaviour\":\"Stationary\",\"optional\":null,\"abilities\":[],\"notes\":null}";
            Assert.Equal("{\n"
                + "  \"$schema\": \"../schemas/test-items.schema.json\",\n"
                + "  \"kind\": \"test-items\",\n"
                + "  \"schemaVersion\": 1,\n"
                + "  \"meta\": {\"source\":\"synthetic\",\"provenance\":\"[W] test data\"},\n"
                + "  \"envelope\": {\"capturedGuid\":\"10450075662279202379\",\"flag\":1},\n"
                + "  \"entries\": [\n"
                + "    " + entry2 + ",\n"
                + "    " + entry1 + "\n"
                + "  ]\n"
                + "}\n", text);
            Assert.Equal("{\n  \"kind\": \"test-items\",\n  \"schemaVersion\": 1,\n  \"meta\": {},\n  \"envelope\": {},\n  \"entries\": []\n}\n",
                Encoding.UTF8.GetString(DefinitionJson.WriteFile(new DefinitionFile { SchemaVersion = 1 }, Items)));
        }

        [Fact]
        public void AFile_ReadBack_WritesTheSameBytes_AndKeepsTheEnvelope()
        {
            byte[] written = DefinitionJson.WriteFile(SampleFile(), Items);
            DefinitionFile read = DefinitionJson.ReadFile(written, Items, "items/sample.json");
            Assert.Equal(written, DefinitionJson.WriteFile(read, Items));
            Assert.Equal("items/sample.json", read.Path);
            Assert.Equal("../schemas/test-items.schema.json", read.SchemaRef);
            Assert.Equal("synthetic", read.Meta.Source);
            Assert.True(read.HasEnvelope);
            TestEnvelope envelope = DefinitionJson.Envelope<TestEnvelope>(read.Envelope);
            Assert.Equal(0x91062072AE1B564Bul, envelope.CapturedGuid);
            Assert.Equal((byte)1, envelope.Flag);
            Assert.Equal(new uint[] { 2, 1 }, read.Entries.Cast<TestItem>().Select(i => i.Id).ToArray());
            Assert.Equal("aé", ((TestItem)read.Entries[1]).Model);
            Assert.Equal("test-items", DefinitionJson.PeekKind(written));
            Assert.Null(DefinitionJson.PeekKind(Encoding.UTF8.GetBytes("[1,2]")));
            Assert.Null(DefinitionJson.PeekKind(Encoding.UTF8.GetBytes("not json")));
        }

        [Fact]
        public void MetaExtras_AreKept_AndMetaIsNotData()
        {
            string json = "{\"kind\":\"test-items\",\"schemaVersion\":1,\"meta\":{\"zz\":[1],\"source\":\"s\",\"aa\":{\"b\":1,\"a\":2}},\"entries\":[]}";
            DefinitionFile read = DefinitionJson.ReadFile(Encoding.UTF8.GetBytes(json), Items);
            Assert.Equal(2, read.Meta.Extra.Count);
            Assert.Contains("  \"meta\": {\"source\":\"s\",\"aa\":{\"a\":2,\"b\":1},\"zz\":[1]},\n", Encoding.UTF8.GetString(DefinitionJson.WriteFile(read, Items)));
            Assert.False(read.HasEnvelope);
        }

        [Theory]
        [InlineData("{\"kind\":\"test-named\",\"schemaVersion\":1,\"entries\":[]}", "expected 'test-items'")]
        [InlineData("{\"schemaVersion\":1,\"entries\":[]}", "(missing)")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":2,\"entries\":[]}", "schema version 2")]
        [InlineData("{\"kind\":\"test-items\",\"entries\":[]}", "schemaVersion")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1}", "\"entries\"")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1,\"entries\":{}}", "\"entries\"")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1,\"entries\":[],\"extra\":1}", "unknown top-level property 'extra'")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1,\"envelope\":[],\"entries\":[]}", "\"envelope\" is a JSON object")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1,\"meta\":{\"source\":1},\"entries\":[]}", "meta.source")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1,\"entries\":[{\"id\":1},5]}", "entry 1 is not a JSON object")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1,\"entries\":[{\"id\":1},{\"id\":2,\"modle\":\"x\"}]}", "entry 1:")]
        [InlineData("{\"kind\":\"test-items\",\"schemaVersion\":1,\"entries\":[{\"id\":1,\"guid\":\"x\"}]}", "entry 0:")]
        [InlineData("{\"kind\":\"test-items\",\"kind\":\"test-items\",\"schemaVersion\":1,\"entries\":[]}", "not valid JSON")]
        [InlineData("[]", "a JSON object")]
        public void AFile_IsReadStrictly(string json, string reason)
        {
            DefinitionException e = Assert.Throws<DefinitionException>(() => DefinitionJson.ReadFile(Encoding.UTF8.GetBytes(json), Items, "items/bad.json"));
            Assert.Contains(reason, e.Message);
            Assert.Contains("items/bad.json", e.Message);
        }

        [Fact]
        public void WritingANonFiniteFloat_FailsUnlessTheKindAllowsIt()
        {
            var file = new DefinitionFile { SchemaVersion = 1, Entries = new object[] { new TestItem { Id = 1, Scale = float.NaN } } };
            Assert.Throws<JsonException>(() => DefinitionJson.WriteFile(file, Items));
            DefinitionKindInfo floats = Kinds.Get<TestFloats>();
            byte[] written = DefinitionJson.WriteFile(new DefinitionFile { SchemaVersion = 1, Entries = new object[] { new TestFloats { Id = 1, Value = float.NaN } } }, floats);
            Assert.True(float.IsNaN(((TestFloats)DefinitionJson.ReadFile(written, floats).Entries[0]).Value));
        }

        // ---- the codec-test pattern of the definition wire records ----------------------------------------------

        [Fact]
        public void AWireRecord_ReadFromItsBytes_WritesThemBack_DirectlyAndThroughJson()
        {
            byte[] dump = GamePacketWriter.Build(w =>
            {
                w.Write(3040u);
                w.Write("Wield_A5.adr");
                w.Write(BitConverter.UInt32BitsToSingle(0x3F8CCCCD));   // 1.1f
                w.Write(0x91062072AE1B564Bul);
                w.Write(2u);
                w.Write(5u);
                w.Write(6u);
                w.WriteBytes(new byte[] { 0xDE, 0xAD });
            });
            var reader = new GamePacketReader(dump);
            var record = new TestWireRecord();
            record.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);                                   // nothing left over
            Assert.Equal(dump, GamePacketWriter.Build(record.Write));                  // Write(Read(dump)) == dump
            DefinitionKindInfo kind = Kinds.Get<TestWireRecord>();
            TestWireRecord viaJson = DefinitionJson.RoundTrip(record, kind.JsonOptions);
            Assert.Equal(dump, GamePacketWriter.Build(viaJson.Write));                 // ... and after a JSON round trip
            Assert.Equal("3040", kind.KeyOf(viaJson));
        }
    }
}
