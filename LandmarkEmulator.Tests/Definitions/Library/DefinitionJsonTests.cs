namespace LandmarkEmulator.Tests.Definitions.Library
{
    /// <summary>
    /// The value rules of the definition JSON (LandmarkEmulator.Definitions, DefinitionJson; rewrite step S1): every
    /// value a definition holds survives a write and a read exactly. u64 / i64 as decimal strings, floats bit for bit,
    /// opaque bytes and non-UTF-8 strings as $bytes, enums by name, and strict reading.
    /// </summary>
    public sealed class DefinitionJsonTests
    {
        private static readonly JsonSerializerOptions AllowNonFinite = DefinitionJson.OptionsFor(allowNonFinite: true);

        [Theory]
        [InlineData(0ul, "\"0\"")]
        [InlineData(9007199254740993ul, "\"9007199254740993\"")]          // 2^53 + 1: a JSON number loses the last digit in a double
        [InlineData(ulong.MaxValue, "\"18446744073709551615\"")]
        public void U64_IsADecimalString_AndReadsBackExactly(ulong value, string json)
        {
            Assert.Equal(json, DefinitionJson.Serialize(value));
            Assert.Equal(value, DefinitionJson.Deserialize<ulong>(json));
            // A plain number is accepted on read (exact here), so a hand-written file is not refused for it.
            Assert.Equal(value, DefinitionJson.Deserialize<ulong>(json.Trim('"')));
        }

        [Theory]
        [InlineData(long.MinValue, "\"-9223372036854775808\"")]
        [InlineData(long.MaxValue, "\"9223372036854775807\"")]
        public void I64_IsADecimalString_AndReadsBackExactly(long value, string json)
        {
            Assert.Equal(json, DefinitionJson.Serialize(value));
            Assert.Equal(value, DefinitionJson.Deserialize<long>(json));
        }

        [Theory]
        [InlineData("\"12a\"")]
        [InlineData("\"-1\"")]
        [InlineData("\" 12\"")]
        [InlineData("true")]
        public void U64_RefusesWhatIsNotAPlainDecimal(string json)
            => Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<ulong>(json));

        [Fact]
        public void F32_SpecialValues_RoundTripBitForBit()
        {
            uint[] bits =
            {
                0x00000000, 0x80000000,                 // +0, -0
                0x00000001, 0x80000001, 0x007FFFFF,     // subnormals
                0x00800000, 0x7F7FFFFF, 0xFF7FFFFF,     // smallest normal, largest finite, most negative
                0x3F800000, 0x3DCCCCCD, 0x3EAAAAAB,     // 1, 0.1f, 1/3f
                0x4B000001, 0x4CBEBC20,                 // 8388609, 1e8
            };
            foreach (uint b in bits)
                AssertF32RoundTrip(BitConverter.UInt32BitsToSingle(b));
            Assert.Equal("-0", DefinitionJson.Serialize(-0f));
            Assert.Equal("0.1", DefinitionJson.Serialize(0.1f));
        }

        [Fact]
        public void F32_RandomBitPatterns_RoundTripBitForBit()
        {
            var random = new Random(0x51DEF5);
            int checkedValues = 0;
            while (checkedValues < 200_000)
            {
                float value = BitConverter.UInt32BitsToSingle((uint)random.NextInt64(0, 1L << 32));
                if (!float.IsFinite(value))
                    continue;
                AssertF32RoundTrip(value);
                checkedValues++;
            }
        }

        [Fact]
        public void F64_RandomBitPatterns_RoundTripBitForBit()
        {
            var random = new Random(0x64DEF5);
            var buffer = new byte[8];
            int checkedValues = 0;
            while (checkedValues < 100_000)
            {
                random.NextBytes(buffer);
                double value = BitConverter.ToDouble(buffer);
                if (!double.IsFinite(value))
                    continue;
                string json = DefinitionJson.Serialize(value);
                Assert.Equal(BitConverter.DoubleToUInt64Bits(value), BitConverter.DoubleToUInt64Bits(DefinitionJson.Deserialize<double>(json)), json);
                checkedValues++;
            }
            Assert.Equal("-0", DefinitionJson.Serialize(-0d));
        }

        private static void AssertF32RoundTrip(float value)
        {
            string json = DefinitionJson.Serialize(value);
            float back = DefinitionJson.Deserialize<float>(json);
            if (BitConverter.SingleToUInt32Bits(back) != BitConverter.SingleToUInt32Bits(value))
                Assert.Fail($"f32 {BitConverter.SingleToUInt32Bits(value):x8} wrote {json}, read back {BitConverter.SingleToUInt32Bits(back):x8}");
        }

        [Fact]
        public void NonFiniteFloats_AreRefused_UnlessTheKindAllowsThem()
        {
            Assert.Throws<JsonException>(() => DefinitionJson.Serialize(float.NaN));
            Assert.Throws<JsonException>(() => DefinitionJson.Serialize(float.PositiveInfinity));
            Assert.Throws<JsonException>(() => DefinitionJson.Serialize(double.NegativeInfinity));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<float>("{\"$f32\":\"7fc00000\"}"));
            // A number too big for f32 parses to infinity: refused, whatever the kind allows.
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<float>("1e39"));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<float>("1e39", AllowNonFinite));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<double>("1e309"));
        }

        [Fact]
        public void NonFiniteFloats_WhenAllowed_KeepTheirExactBits()
        {
            float nanWithPayload = BitConverter.UInt32BitsToSingle(0x7FC00123);
            string json = DefinitionJson.Serialize(nanWithPayload, AllowNonFinite);
            Assert.Equal("{\"$f32\":\"7fc00123\"}", json);
            Assert.Equal(0x7FC00123u, BitConverter.SingleToUInt32Bits(DefinitionJson.Deserialize<float>(json, AllowNonFinite)));
            Assert.Equal("{\"$f32\":\"ff800000\"}", DefinitionJson.Serialize(float.NegativeInfinity, AllowNonFinite));
            Assert.Equal("{\"$f64\":\"7ff0000000000000\"}", DefinitionJson.Serialize(double.PositiveInfinity, AllowNonFinite));
            Assert.Equal(double.PositiveInfinity, DefinitionJson.Deserialize<double>("{\"$f64\":\"7ff0000000000000\"}", AllowNonFinite));
            // The $f form holds only non-finite values (one spelling per value).
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<float>("{\"$f32\":\"3f800000\"}", AllowNonFinite));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<float>("{\"$f32\":\"7fc0\"}", AllowNonFinite));
            // A kind that allows them, through its options.
            DefinitionKindInfo kind = DefinitionKinds.Of(typeof(TestFloats)).Get<TestFloats>();
            var entry = new TestFloats { Id = 1, Value = float.NaN, Wide = double.NegativeInfinity };
            TestFloats back = DefinitionJson.RoundTrip(entry, kind.JsonOptions);
            Assert.Equal(BitConverter.SingleToUInt32Bits(float.NaN), BitConverter.SingleToUInt32Bits(back.Value));
            Assert.Equal(double.NegativeInfinity, back.Wide);
        }

        [Fact]
        public void Bytes_AreDollarBytesObjects()
        {
            Assert.Equal("{\"$bytes\":\"AAH/\"}", DefinitionJson.Serialize(new byte[] { 0, 1, 255 }));
            Assert.Equal(new byte[] { 0, 1, 255 }, DefinitionJson.Deserialize<byte[]>("{\"$bytes\":\"AAH/\"}"));
            Assert.Equal("{\"$bytes\":\"\"}", DefinitionJson.Serialize(Array.Empty<byte>()));
            Assert.Equal(0, DefinitionJson.Deserialize<byte[]>("{\"$bytes\":\"\"}").Length);
            Assert.Equal("null", DefinitionJson.Serialize<byte[]>(null));
            Assert.Null(DefinitionJson.Deserialize<byte[]>("null"));
            // The serializer's own form (a bare base64 string) is not a definition's.
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<byte[]>("\"AAH/\""));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<byte[]>("{\"$bytes\":\"AAH/\",\"x\":1}"));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<byte[]>("{\"$bytes\":\"not base64!\"}"));
        }

        [Fact]
        public void WireString_IsAPlainString_WhenValidUtf8_AndDollarBytesOtherwise()
        {
            WireString text = "Wield_Gun1H_A5 é中";
            string json = DefinitionJson.Serialize(text);
            Assert.Equal("\"Wield_Gun1H_A5 é中\"", json);                 // non-ASCII written as is
            Assert.Equal(text, DefinitionJson.Deserialize<WireString>(json));

            var invalid = new WireString(new byte[] { 0x41, 0xC3, 0x28, 0xFF });  // 'A', a broken 2-byte sequence, 0xFF
            Assert.False(invalid.IsValidUtf8);
            json = DefinitionJson.Serialize(invalid);
            Assert.Equal("{\"$bytes\":\"QcMo/w==\"}", json);
            WireString back = DefinitionJson.Deserialize<WireString>(json);
            Assert.Equal(invalid.ToArray(), back.ToArray());
            // $bytes is only for bytes a string cannot hold (one spelling per value).
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<WireString>("{\"$bytes\":\"QUJD\"}"));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<WireString>("null"));
        }

        [Fact]
        public void WireString_KeepsBytesTheStringReaderWouldChange()
        {
            byte[] wire = GamePacketWriter.Build(w =>
            {
                w.Write(4u);
                w.WriteBytes(new byte[] { 0x41, 0xC3, 0x28, 0xFF });
            });
            // The plain string read replaces the broken sequence: writing it back changes the bytes.
            string lossy = new GamePacketReader(wire).ReadString();
            Assert.NotEqual(wire, GamePacketWriter.Build(w => w.Write(lossy)));
            // WireString keeps them.
            WireString exact = WireString.Read(new GamePacketReader(wire));
            Assert.Equal(wire, GamePacketWriter.Build(exact.Write));
            Assert.Equal(lossy, exact.Text);
            // The u16-length form.
            byte[] shortWire = GamePacketWriter.Build(w => { w.Write((ushort)2); w.WriteBytes(new byte[] { 0x68, 0x69 }); });
            WireString hi = WireString.ReadShort(new GamePacketReader(shortWire));
            Assert.Equal("hi", hi.Text);
            Assert.Equal(shortWire, GamePacketWriter.Build(hi.WriteShort));
            Assert.Equal(default(WireString), WireString.Empty);
            Assert.Equal("", default(WireString).Text);
        }

        [Fact]
        public void Vectors_AreArraysOfExactFloats()
        {
            Assert.Equal("[1,-0,0.1]", DefinitionJson.Serialize(new Vector3(1, -0f, 0.1f)));
            Vector3 v = DefinitionJson.Deserialize<Vector3>("[1,-0,0.1]");
            Assert.Equal(BitConverter.SingleToUInt32Bits(-0f), BitConverter.SingleToUInt32Bits(v.Y));
            Assert.Equal(new Quaternion(0, 0, 0.70710677f, 0.70710677f),
                DefinitionJson.RoundTrip(new Quaternion(0, 0, 0.70710677f, 0.70710677f)));
            Assert.Equal(new Vector4(1, 2, 3, 4), DefinitionJson.Deserialize<Vector4>("[1,2,3,4]"));
            Assert.Equal(new Vector2(5, 6), DefinitionJson.RoundTrip(new Vector2(5, 6)));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<Vector3>("[1,2]"));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<Vector3>("[1,2,3,4]"));
            Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<Vector3>("{\"x\":1}"));
        }

        [Fact]
        public void Enums_AreNames_AndAnUnnamedValueStaysANumber()
        {
            Assert.Equal("\"Wander\"", DefinitionJson.Serialize(TestBehaviour.Wander));
            Assert.Equal(TestBehaviour.Stationary, DefinitionJson.Deserialize<TestBehaviour>("\"Stationary\""));
            Assert.Equal("7", DefinitionJson.Serialize((TestBehaviour)7));
            Assert.Equal((TestBehaviour)7, DefinitionJson.Deserialize<TestBehaviour>("7"));
        }

        [Fact]
        public void Entries_AreCamelCase_InDeclarationOrder_WithNulls_AndWithoutComputedProperties()
        {
            Assert.Equal("{\"id\":3,\"name\":\"Dash\"}", DefinitionJson.Serialize(new TestAbility { Id = 3, Name = "Dash" }));
            var item = new TestItem { Id = 1 };
            string json = DefinitionJson.Serialize(item);
            Assert.Equal("{\"id\":1,\"model\":null,\"guid\":\"0\",\"signed\":\"0\",\"scale\":0,\"weight\":0,\"blob\":null,\"raw\":\"\","
                + "\"position\":[0,0,0],\"rotation\":[0,0,0,0],\"behaviour\":\"Stationary\",\"optional\":null,\"abilities\":[],\"notes\":null}", json);
            Assert.False(json.Contains("abilityCount"), "a get-only property is not data");
        }

        [Fact]
        public void AFullEntry_RoundTripsToTheSameJson()
        {
            var item = new TestItem
            {
                Id = 3040,
                Model = "Wield_Gun1H_Gunslinger_A5_000.adr",
                Guid = 0x91062072AE1B564B,
                Signed = -5,
                Scale = 1.1f,
                Weight = 2.5e-300,
                Blob = new byte[] { 9, 8, 7 },
                Raw = new WireString(new byte[] { 0xFE }),
                Position = new Vector3(-1.5f, 2, 1e-30f),
                Rotation = Quaternion.Identity,
                Behaviour = TestBehaviour.Wander,
                Optional = 12,
                Abilities = { new TestAbility { Id = 1067, Name = "Combat" } },
                Notes = "[P] as captured",
            };
            string json = DefinitionJson.Serialize(item);
            TestItem back = DefinitionJson.Deserialize<TestItem>(json);
            Assert.Equal(json, DefinitionJson.Serialize(back));
            Assert.Equal(0x91062072AE1B564Bul, back.Guid);
            Assert.Equal(new byte[] { 0xFE }, back.Raw.ToArray());
            Assert.Equal(12u, back.Optional);
        }

        [Theory]
        [InlineData("{\"id\":1,\"nmae\":\"typo\"}")]                 // unknown property
        [InlineData("{\"id\":1,\"id\":2}")]                          // duplicate property
        [InlineData("{\"id\":1,}")]                                  // trailing comma
        [InlineData("{\"id\":1 /* note */}")]                        // comment
        [InlineData("{\"Id\":1}")]                                   // names are case-sensitive
        [InlineData("{\"id\":\"1\"}")]                               // a u32 is a number
        public void Reading_IsStrict(string json)
            => Assert.Throws<JsonException>(() => DefinitionJson.Deserialize<TestAbility>(json));

        [Fact]
        public void CanonicalJson_SortsKeysAtEveryLevel_AndKeepsArrayOrder()
        {
            using JsonDocument document = JsonDocument.Parse("{ \"b\": [3, 1, {\"z\": 1, \"a\": \"é\"}], \"a\": { \"y\": true, \"x\": null } }");
            Assert.Equal("{\"a\":{\"x\":null,\"y\":true},\"b\":[3,1,{\"a\":\"é\",\"z\":1}]}", CanonicalJson.ToText(document.RootElement));
            using JsonDocument other = JsonDocument.Parse("{\"a\":{\"y\":true,\"x\":null},\"b\":[3,1,{\"a\":\"é\",\"z\":1}]}");
            Assert.Equal(CanonicalJson.Sha256(document.RootElement), CanonicalJson.Sha256(other.RootElement));
        }
    }
}
