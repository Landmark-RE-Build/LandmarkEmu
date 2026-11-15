// PropsCodecTests.cs: the PropBase prop definition list and tint palette codecs against the shipped captures (rewrite
// step S2, the definition codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Tests.Definitions.Codecs
{
    /// <summary>
    /// <see cref="PropBaseList"/> / <see cref="PropBaseEntry"/> (PropBase 0x0A, <c>145-PropBase</c>) and
    /// <see cref="PropTintPalette"/> / <see cref="PropTintGroup"/> / <see cref="PropTintValue"/> (PropBase 0x17,
    /// <c>PropTints.bin</c>): each capture reads to its last byte and writes back byte for byte, as a whole body, record
    /// by record, and after a JSON round trip; the record counts and keys are the contract's; and the bodies equal the
    /// S0 goldens of what the server sends today. Read-only: the dumps and goldens are only read, no game state is used.
    /// </summary>
    public sealed class PropsCodecTests
    {
        /// <summary>The u64 both captures carry after their sub (bytes 91 06 20 72 ae 1b 56 4b).</summary>
        private const ulong CapturedGuid = 0x4B56_1BAE_7220_0691;

        /// <summary>The player the S0 tint golden was sent to (DefinitionGoldenTests).</summary>
        private const ulong TintGoldenPlayer = 0x7D00_0001;

        private static byte[] Dump(string name) => File.ReadAllBytes(PacketDumps.PathOf(name));

        /// <summary>The PropBase 0x0A body the codec covers: the capture after its u16 opcode and u8 sub.</summary>
        private static byte[] PropBaseBody()
        {
            byte[] dump = Dump("145-PropBase");
            Assert.Equal(353_734, dump.Length);
            Assert.Equal(new byte[] { 0xED, 0x00, 0x0A }, dump[..3]);
            return dump[3..];
        }

        /// <summary>The 0x17 body the codec covers: the capture (which has no opcode) after its u8 sub.</summary>
        private static byte[] TintBody()
        {
            byte[] dump = Dump("PropTints.bin");
            Assert.Equal(3_066, dump.Length);
            Assert.Equal(0x17, dump[0]);
            return dump[1..];
        }

        /// <summary>A golden body (S0, LandmarkEmulator.Tests/Golden/Definitions/ReferenceData), read only.</summary>
        private static byte[] GoldenBody(string name)
        {
            string path = Path.Combine(Golden.Folder, "Definitions", "ReferenceData", name + ".hex");
            return Golden.ParseBlocks(File.ReadAllText(path), path, packets: false)[0];
        }

        private static T ReadAll<T>(byte[] body) where T : IZoneRecord, new()
        {
            var reader = new GamePacketReader(body);
            var value = new T();
            value.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            return value;
        }

        private static uint Position(GamePacketReader reader) => reader.TotalBytes - reader.BytesRemaining;

        /// <summary>Reads <paramref name="count"/> records from <paramref name="reader"/> and returns each with its own bytes.</summary>
        private static List<(T Record, byte[] Bytes)> ReadRecords<T>(GamePacketReader reader, byte[] body, uint count) where T : IZoneRecord, new()
        {
            var records = new List<(T, byte[])>();
            for (uint i = 0; i < count; i++)
            {
                uint start = Position(reader);
                var record = new T();
                record.Read(reader);
                records.Add((record, body[(int)start..(int)Position(reader)]));
            }
            return records;
        }

        /// <summary>One record read from exactly its bytes leaves nothing over and writes them back, directly and after JSON.</summary>
        private static void AssertRecordRoundTrips<T>(byte[] bytes, string what) where T : IZoneRecord, new()
        {
            var reader = new GamePacketReader(bytes);
            var record = new T();
            record.Read(reader);
            if (reader.BytesRemaining != 0)
                Assert.Fail($"{what}: {reader.BytesRemaining} bytes left over.");
            if (!GamePacketWriter.Build(record.Write).AsSpan().SequenceEqual(bytes))
                Assert.Fail($"{what}: Write(Read(bytes)) differs from the captured bytes.");
            T viaJson = DefinitionJson.RoundTrip(record);
            if (!GamePacketWriter.Build(viaJson.Write).AsSpan().SequenceEqual(bytes))
                Assert.Fail($"{what}: the bytes differ after a JSON round trip.");
        }

        // ---- PropBase 0x0A: the prop definition list --------------------------------------------------------------

        [Fact]
        public void PropBaseList_ReadsTheCaptureToItsLastByte_AndWritesItBack()
        {
            byte[] body = PropBaseBody();
            PropBaseList list = ReadAll<PropBaseList>(body);

            Assert.Equal(1_982, list.Entries.Count);
            Assert.Equal(CapturedGuid, list.PlayerGuid);
            Assert.Equal(1, body[8]);                                  // the status byte is a real 0/1 bool
            Assert.True(list.Success);
            Assert.Equal(0u, list.ErrorCode);
            Assert.Equal(0ul, list.Unknown28);
            Assert.Equal(body, GamePacketWriter.Build(list.Write));
        }

        [Fact]
        public void PropBaseEntries_EachReadFromItsOwnBytes_WriteThemBack_DirectlyAndThroughJson()
        {
            byte[] body = PropBaseBody();
            var reader = new GamePacketReader(body);
            reader.ReadULong();
            Assert.True(reader.ReadBool());
            uint count = reader.ReadUInt();
            Assert.Equal(1_982u, count);

            List<(PropBaseEntry Record, byte[] Bytes)> entries = ReadRecords<PropBaseEntry>(reader, body, count);
            Assert.Equal(0u, reader.BytesRemaining);
            for (int i = 0; i < entries.Count; i++)
                AssertRecordRoundTrips<PropBaseEntry>(entries[i].Bytes, $"PropBase entry {i} (prop id {entries[i].Record.PropId})");
        }

        [Fact]
        public void PropBaseList_ThroughJson_WritesTheSameBytes()
        {
            byte[] body = PropBaseBody();
            PropBaseList viaJson = DefinitionJson.RoundTrip(ReadAll<PropBaseList>(body));
            Assert.Equal(body, GamePacketWriter.Build(viaJson.Write));
        }

        [Fact]
        public void PropBaseList_PropIdsAreUnique_AndEveryFloatIsFinite()
        {
            PropBaseList list = ReadAll<PropBaseList>(PropBaseBody());
            Assert.Equal(list.Entries.Count, list.Entries.Select(e => e.PropId).Distinct().Count());
            Assert.Equal(3u, list.Entries.Min(e => e.PropId));
            Assert.Equal(3_013u, list.Entries.Max(e => e.PropId));
            // No NaN / infinity: the definition kind needs no AllowNonFinite.
            Assert.All(list.Entries, e => Assert.True(float.IsFinite(e.Unknown4C) && float.IsFinite(e.Unknown50), $"prop {e.PropId}"));
        }

        [Fact]
        public void PropBaseList_AsTheServerSendsIt_EqualsTheS0Golden()
        {
            // The golden is the body after the u16 opcode, so it starts with the u8 sub 0x0A.
            PropBaseList list = ReadAll<PropBaseList>(PropBaseBody());
            byte[] sent = GamePacketWriter.Build(w => { w.Write((byte)0x0A); list.Write(w); });
            Assert.Equal(GoldenBody("PropBase"), sent);
        }

        [Fact]
        public void PropBaseEntry_Json_UsesTheDeclaredNames()
        {
            PropBaseList list = ReadAll<PropBaseList>(PropBaseBody());
            string json = DefinitionJson.Serialize(list.Entries[0]);
            using JsonDocument document = JsonDocument.Parse(json);
            Assert.Equal(new[] { "modelFile", "propId", "internalName", "text", "unknown4C", "unknown50", "imageSetId", "unknown58", "unknown5C", "modelId" },
                document.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
            Assert.Equal(3u, document.RootElement.GetProperty("propId").GetUInt32());

            // The u64 is a decimal string in JSON.
            using JsonDocument listJson = JsonDocument.Parse(DefinitionJson.Serialize(list));
            Assert.Equal(CapturedGuid.ToString(CultureInfo.InvariantCulture), listJson.RootElement.GetProperty("playerGuid").GetString());
        }

        // ---- PropBase 0x17: the tint palette ----------------------------------------------------------------------

        [Fact]
        public void PropTintPalette_ReadsTheCaptureToItsLastByte_AndWritesItBack()
        {
            byte[] body = TintBody();
            PropTintPalette palette = ReadAll<PropTintPalette>(body);

            Assert.Equal(CapturedGuid, palette.PlayerGuid);
            Assert.Equal(1, body[8]);                                  // the status byte is a real 0/1 bool
            Assert.True(palette.Success);
            PropTintGroup group = Assert.Single(palette.Groups);
            Assert.Equal(59, palette.Tints.Count);
            Assert.Equal(59, group.TintIds.Count);
            Assert.Equal(palette.Tints.Select(t => t.ArtTintId).ToList(), group.TintIds);
            Assert.Equal(body, GamePacketWriter.Build(palette.Write));
        }

        [Fact]
        public void PropTintRecords_EachReadFromItsOwnBytes_WriteThemBack_DirectlyAndThroughJson()
        {
            byte[] body = TintBody();
            var reader = new GamePacketReader(body);
            reader.ReadULong();
            Assert.True(reader.ReadBool());
            List<(PropTintGroup Record, byte[] Bytes)> groups = ReadRecords<PropTintGroup>(reader, body, reader.ReadUInt());
            List<(PropTintValue Record, byte[] Bytes)> tints = ReadRecords<PropTintValue>(reader, body, reader.ReadUInt());
            Assert.Equal(0u, reader.BytesRemaining);
            Assert.Single(groups);
            Assert.Equal(59, tints.Count);

            for (int i = 0; i < groups.Count; i++)
                AssertRecordRoundTrips<PropTintGroup>(groups[i].Bytes, $"tint group {i} (id {groups[i].Record.Id})");
            for (int i = 0; i < tints.Count; i++)
                AssertRecordRoundTrips<PropTintValue>(tints[i].Bytes, $"tint {i} (art tint id {tints[i].Record.ArtTintId})");
        }

        [Fact]
        public void PropTintPalette_ThroughJson_WritesTheSameBytes_AndKeysAreUnique()
        {
            byte[] body = TintBody();
            PropTintPalette palette = ReadAll<PropTintPalette>(body);
            Assert.Equal(body, GamePacketWriter.Build(DefinitionJson.RoundTrip(palette).Write));

            Assert.Equal(59, palette.Tints.Select(t => t.ArtTintId).Distinct().Count());
            Assert.Equal(59, palette.Tints.Select(t => t.AliasHash).Distinct().Count());
            Assert.Equal(59, palette.Tints.Select(t => t.Alias).Distinct().Count());
            Assert.All(palette.Tints, t => Assert.Equal(t.ArtTintId, t.Key));
            Assert.Equal(palette.Groups[0].Id, palette.Groups[0].Key);
        }

        [Fact]
        public void PropTintPalette_WithTheRecipientsGuid_EqualsTheS0Golden()
        {
            // The server sends the captured palette with the recipient's guid over the u64 (Props.SendTintList), so the
            // per-send field set to the golden's player gives the golden body (sub 0x17 first).
            PropTintPalette palette = ReadAll<PropTintPalette>(TintBody());
            palette.PlayerGuid = TintGoldenPlayer;
            byte[] sent = GamePacketWriter.Build(w => { w.Write((byte)0x17); palette.Write(w); });
            Assert.Equal(GoldenBody("PropTints"), sent);
        }

        [Fact]
        public void BothCaptures_CarryTheSameU64()
        {
            Assert.Equal(ReadAll<PropBaseList>(PropBaseBody()).PlayerGuid, ReadAll<PropTintPalette>(TintBody()).PlayerGuid);
            Assert.Equal(new byte[] { 0x91, 0x06, 0x20, 0x72, 0xAE, 0x1B, 0x56, 0x4B }, PropBaseBody()[..8]);
        }

        // ---- the reply status and short input --------------------------------------------------------------------

        [Fact]
        public void AFailedReply_CarriesTheErrorCodeAndTheU64_BothWays()
        {
            var list = new PropBaseList { PlayerGuid = 7, Success = false, ErrorCode = 3, Unknown28 = 0x1122_3344_5566_7788 };
            byte[] bytes = GamePacketWriter.Build(list.Write);
            byte[] expected = GamePacketWriter.Build(w =>
            {
                w.Write(7ul);
                w.Write((byte)0);
                w.Write(3u);
                w.Write(0x1122_3344_5566_7788ul);
                w.Write(0u);
            });
            Assert.Equal(expected, bytes);
            PropBaseList back = ReadAll<PropBaseList>(bytes);
            Assert.False(back.Success);
            Assert.Equal(3u, back.ErrorCode);
            Assert.Equal(0x1122_3344_5566_7788ul, back.Unknown28);

            var palette = new PropTintPalette { PlayerGuid = 9, Success = false, ErrorCode = 5, Unknown28 = 6 };
            byte[] paletteBytes = GamePacketWriter.Build(palette.Write);
            Assert.Equal(8 + 1 + 4 + 8 + 4 + 4, paletteBytes.Length);
            PropTintPalette paletteBack = ReadAll<PropTintPalette>(paletteBytes);
            Assert.Equal((false, 5u, 6ul), (paletteBack.Success, paletteBack.ErrorCode, paletteBack.Unknown28));
        }

        [Fact]
        public void ASuccessfulReply_LeavesTheErrorFieldsOffTheWire()
        {
            var list = new PropBaseList { PlayerGuid = 7, ErrorCode = 3, Unknown28 = 4 };
            Assert.Equal(8 + 1 + 4, GamePacketWriter.Build(list.Write).Length);
            PropBaseList back = ReadAll<PropBaseList>(GamePacketWriter.Build(list.Write));
            Assert.Equal((true, 0u, 0ul), (back.Success, back.ErrorCode, back.Unknown28));
        }

        [Fact]
        public void TruncatedInput_Throws()
        {
            // A short fixed-size field throws ArgumentException from GamePacketReader (a short string would throw
            // EndOfStreamException); either way nothing is defaulted.
            byte[] body = PropBaseBody();
            Assert.Throws<ArgumentException>(() => new PropBaseList().Read(new GamePacketReader(body[..^1])));
            byte[] tints = TintBody();
            Assert.Throws<ArgumentException>(() => new PropTintPalette().Read(new GamePacketReader(tints[..^1])));
            Assert.Throws<ArgumentException>(() => new PropTintValue().Read(new GamePacketReader(new byte[] { 1, 0, 0, 0, 1, 0 })));
        }
    }
}
