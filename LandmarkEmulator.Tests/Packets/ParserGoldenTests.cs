namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The capture parser's zone decoding, pinned over the captured packets in
    /// <c>LandmarkEmulator.Tests/Data/PacketDumps</c> (rewrite step W0.6, docs/refactor-plan.md "Packet models":
    /// the parser decodes through the registry, and its JSON must stay identical for the models that already existed).
    /// For each dump: the opcode line the parser logs and, where a model reads it, the model as the parser writes it
    /// (Newtonsoft JSON, indented), or the read failure. Every dump is a whole server packet (opcode first). A JSON text
    /// over <see cref="WholeUpTo"/> characters (SendSelf's is 7 MB, the raw bodies' base64 hundreds of KB) is pinned by its
    /// SHA-256 and length plus its first lines, cut at <see cref="LineCut"/> characters, so the golden stays small.
    /// <para>The decoding is the parser's own (CaptureSessionParser.HandleZonePacket): the opcode codec for the log line,
    /// <see cref="LandmarkEmulator.Parser.ZoneDecoding.Decode"/> for the model (since W0.6 the protocol registry; recorded
    /// when it was the world's message table and CaptureReading.Read), the JSON writer.</para>
    /// <para><b>One file per family</b> (Phase 4 core step 2; it was one core file, <c>PacketDumps.txt</c>, that every lane
    /// whose model starts to decode a dump had to re-record): <c>Golden/Parser/0x&lt;base&gt;-&lt;Family&gt;[-&lt;lane&gt;].txt</c>,
    /// named like the handler-table golden (<see cref="Handlers.HandlerTableGoldenTests.FileOf(ushort, uint?)"/>: the
    /// family of the dump's first two bytes, and the lane slice when the packet's (base, sub) belongs to another lane than
    /// the family, the sub read with the family's width from <see cref="ZoneFamilies"/>), so the lane that owns the
    /// packet owns its file (<c>tools/refactor/lanes.tsv</c>). A dump whose opcode the codec does not know goes to
    /// <c>Unknown.txt</c>. Each file holds its dumps' blocks (<c>== &lt;dump file&gt;</c>, then the decoding) in dump-name
    /// order; the blocks are what the one file held.</para>
    /// </summary>
    public sealed class ParserGoldenTests
    {
        private static readonly string[] Dumps = { "LandmarkEmulator.Tests", "Data", "PacketDumps" };

        /// <summary>The golden folder, below <c>Golden/</c>.</summary>
        private const string Folder = "Parser";

        /// <summary>The golden file of a dump whose opcode the codec does not know.</summary>
        private const string UnknownFile = "Unknown";

        private const string Description = "The parser's zone decoding of the Resources/PacketDumps files of one family: per dump the "
            + "opcode line, then the model's JSON (ParserGoldenTests).";

        /// <summary>JSON up to this many characters is kept whole.</summary>
        private const int WholeUpTo = 64 * 1024;

        /// <summary>How many lines of a longer JSON text are kept, and where each is cut.</summary>
        private const int HeadLines = 60, LineCut = 160;

        /// <summary>Every golden file (its name without <c>.txt</c>), one test case each.</summary>
        public static IEnumerable<object[]> Files => Table().Keys.Select(f => new object[] { f });

        [Theory]
        [MemberData(nameof(Files))]
        public void PacketDumps_DecodeAsTheGolden(string file)
            => Golden.MatchText($"{Folder}/{file}", Table()[file], Description);

        /// <summary>Every file in the golden folder is one the dumps give (no stale file after a dump moves).</summary>
        [Fact]
        public void EveryGoldenFile_IsAFileOfTheDumps()
        {
            HashSet<string> expected = Table().Keys.Select(f => f + ".txt").ToHashSet(StringComparer.Ordinal);
            List<string> stale = Directory.EnumerateFiles(Path.Combine(Golden.Folder, Folder), "*.txt").Select(Path.GetFileName)
                .Where(n => !expected.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToList();
            Assert.True(stale.Count == 0, "parser goldens no dump gives (delete them): " + string.Join(", ", stale));
        }

        /// <summary>Not an empty proof: every dump is in a file, and the files are keyed by family and lane.</summary>
        [Fact]
        public void TheDumps_AreFiledByFamily()
        {
            Dictionary<string, string> table = Table();
            int dumps = Directory.GetFiles(Repo.PathOf(Dumps)).Length;
            Assert.True(dumps >= 8, $"{dumps} dumps");
            Assert.Equal(dumps, table.Values.Sum(t => t.Split('\n').Count(l => l.StartsWith("== ", StringComparison.Ordinal))));
            Assert.True(table["0x00ED-Prop"].StartsWith("== 145-PropBase\n[Zone] PropBase", StringComparison.Ordinal));
            Assert.True(table["0x002F-ReferenceData"].Contains("== 39-ReferenceDataItemCategoryDefinitions\n", StringComparison.Ordinal));
            Assert.True(table["0x002F-ReferenceData"].Contains("== 41-ReferenceDataProfileDefinitions\n", StringComparison.Ordinal));
            Assert.True(table[UnknownFile].StartsWith("== PropTints.bin\n[Zone] unknown opcode", StringComparison.Ordinal));
        }

        private static readonly Lazy<Dictionary<string, string>> table = new(Build);

        /// <summary>Golden file name (without <c>.txt</c>) to its text: its dumps' blocks in dump-name order.</summary>
        private static Dictionary<string, string> Table() => table.Value;

        private static Dictionary<string, string> Build()
        {
            var files = new Dictionary<string, StringBuilder>(StringComparer.Ordinal);
            foreach (string path in Directory.GetFiles(Repo.PathOf(Dumps)).OrderBy(Path.GetFileName, StringComparer.Ordinal))
            {
                byte[] data = File.ReadAllBytes(path);
                string file = FileOf(data);
                if (!files.TryGetValue(file, out StringBuilder text))
                    files[file] = text = new StringBuilder();
                text.Append("== ").Append(Path.GetFileName(path)).Append('\n');
                text.Append(Decode(data).Replace("\r\n", "\n")).Append('\n');
            }
            return files.ToDictionary(f => f.Key, f => f.Value.ToString(), StringComparer.Ordinal);
        }

        /// <summary>The golden file of a dump (see the class summary).</summary>
        private static string FileOf(byte[] data)
        {
            if (!ZoneOpcodeCodec.GetOpcode(data).Item1.HasValue)
                return UnknownFile;
            ushort family = (ushort)(data[0] | data[1] << 8);
            uint? sub = ZoneFamilies.TryGet((ZoneBase)family, out ZoneFamily entry) && entry.Width != SubWidth.None
                && entry.TryReadHeader(data, out uint s, out _) ? s : null;
            return Handlers.HandlerTableGoldenTests.FileOf(family, sub);
        }

        /// <summary>What the parser logs for one server zone packet (its HandleZonePacket, with the packet log on).</summary>
        private static string Decode(byte[] data)
        {
            (ZoneMessageOpcode? zoneOpcode, int offset) = ZoneOpcodeCodec.GetOpcode(data);
            if (!zoneOpcode.HasValue)
                return $"[Zone] unknown opcode, {data.Length} bytes";
            int payloadLength = data.Length - offset;
            var lines = new StringBuilder($"[Zone] {zoneOpcode} (0x{(uint)zoneOpcode.Value:X8}) | {payloadLength} bytes\n");
            try
            {
                // The dumps are server packets: read as the client reads them (ToClient).
                IReadable message = LandmarkEmulator.Parser.ZoneDecoding.Decode(data, fromClient: false, zoneOpcode, offset);
                if (message == null)
                    return lines.Append("(no model)").ToString();
                lines.Append(Shown(Newtonsoft.Json.JsonConvert.SerializeObject(message, Newtonsoft.Json.Formatting.Indented)));
            }
            catch (Exception ex)
            {
                lines.Append($"(model read failed / incomplete: {ex.Message})");
            }
            return lines.ToString();
        }

        /// <summary>The JSON text, or for a long one its hash, length and first lines (see the class summary).</summary>
        private static string Shown(string json)
        {
            json = json.Replace("\r\n", "\n");
            if (json.Length <= WholeUpTo)
                return json;
            string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(json)));
            IEnumerable<string> head = json.Split('\n').Take(HeadLines).Select(l => l.Length > LineCut ? l[..LineCut] + " ..." : l);
            return $"(JSON {json.Length} characters, SHA-256 {hash}; the first {HeadLines} lines, cut at {LineCut} characters:)\n"
                + string.Join("\n", head);
        }
    }
}
