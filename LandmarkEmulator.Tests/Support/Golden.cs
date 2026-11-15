namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Golden files: characterisation tests that pin what the server produces today, byte for byte.
    ///
    /// <para><b>What a golden is.</b> A golden is the recorded output of the unchanged code for one test case (a packet
    /// body, a whole sequence of wire packets, or a text dump), kept in the repository under
    /// <c>LandmarkEmulator.Tests/Golden/&lt;Area&gt;/&lt;case&gt;</c>. A test produces the same output again and
    /// compares it with the file. During the server rework (docs/refactor-plan.md) code moves between files and classes
    /// but must not change what goes on the wire; the goldens are what proves that. A golden that differs after a
    /// structural commit means the commit changed behaviour, even if the new bytes look "more right": a real layout fix
    /// is its own commit, traced in the client first, and re-records the golden on purpose.</para>
    ///
    /// <para><b>File formats.</b> Comment lines start with <c>#</c> and are never compared; the first one usually
    /// describes the case.
    /// <list type="bullet">
    /// <item><c>.hex</c> (<see cref="Match"/>): 16 bytes per line, each line starting with its offset as 8 hex
    /// digits, then two spaces, then the bytes in upper-case hex separated by one space:
    /// <c>00000010  0B 0C 0D</c>. An empty output is a file with comment lines only.</item>
    /// <item><c>.hex</c> with packet blocks (<see cref="MatchPackets"/>): one block per packet, each opened by a line
    /// <c>## packet &lt;index&gt;: &lt;opcode&gt;, &lt;n&gt; bytes</c> and followed by that packet's bytes in the same
    /// 16-per-line form (offsets restart at 0 in each block). The opcode name in the block line is only a note for the
    /// reader (it is <see cref="ZoneOpcodeCodec.GetOpcode"/>'s reading of the first bytes): what is compared is the
    /// number of packets and every packet's bytes, so renaming an enum value does not break a golden.</item>
    /// <item><c>.txt</c> (<see cref="MatchText"/>): the text itself, compared line by line (line endings are
    /// normalised to <c>\n</c>, so a CRLF checkout compares equal).</item>
    /// </list></para>
    ///
    /// <para><b>Recording.</b> Goldens are written only when the environment variable <c>GOLDEN_RECORD</c> is
    /// <c>1</c>; the test then passes and prints a <c>[GOLDEN] recorded ...</c> note. A normal test run never writes a
    /// golden: a missing file <b>fails</b> (so a forgotten golden can never be silently created on a machine where the
    /// code has already changed). Record only on a commit that has not changed product code, as its own tests-only
    /// commit:
    /// <code>GOLDEN_RECORD=1 tools/refactor/buildq.sh test     # writes LandmarkEmulator.Tests/Golden/**
    /// git diff --stat LandmarkEmulator.Tests/Golden            # review: only the goldens you meant to (re)record
    /// tools/refactor/buildq.sh test                            # a normal run: must pass against the new files</code>
    /// The files are written into the source tree (found through <see cref="Repo"/>), not the build output, so they
    /// show up in <c>git status</c> and need no csproj content items.</para>
    /// </summary>
    public static class Golden
    {
        /// <summary>The environment variable that turns recording on (value <c>1</c>; anything else is off).</summary>
        public const string RecordVariable = "GOLDEN_RECORD";

        /// <summary>Bytes per line in the .hex form.</summary>
        public const int BytesPerLine = 16;

        /// <summary>Bytes shown before and after the first difference in a failure message.</summary>
        private const int ContextBytes = 8;

        /// <summary>True when this run records goldens (<c>GOLDEN_RECORD=1</c>).</summary>
        public static bool Recording => Environment.GetEnvironmentVariable(RecordVariable) == "1";

        /// <summary>The repository's golden folder, <c>LandmarkEmulator.Tests/Golden</c>.</summary>
        public static string Folder => Repo.PathOf("LandmarkEmulator.Tests", "Golden");

        /// <summary>Where goldens are read and written, and whether this run records. The public entry points use the
        /// repository folder and the environment variable; the harness self-tests use a scratch folder instead.</summary>
        internal sealed record Store(string Root, bool Record);

        private static Store Default => new(Folder, Recording);

        /// <summary>
        /// Compares <paramref name="actual"/> with <c>Golden/&lt;name&gt;.hex</c>.
        /// </summary>
        /// <param name="name">Path below the golden folder without extension, with <c>/</c> between parts, e.g.
        /// <c>"Claims/Unreachable"</c>.</param>
        /// <param name="actual">The bytes the code produced now.</param>
        /// <param name="description">Optional one-line description, written as the file's first comment line when
        /// recording (not compared).</param>
        public static void Match(string name, byte[] actual, string description = null)
            => Match(Default, name, actual, description);

        /// <summary>Compares a sequence of whole wire packets (opcode bytes + body, as <see cref="FakeWorld.Drain"/>
        /// returns them) with <c>Golden/&lt;name&gt;.hex</c>: the same number of packets, each byte-identical.</summary>
        public static void MatchPackets(string name, IReadOnlyList<byte[]> actual, string description = null)
            => MatchPackets(Default, name, actual, description);

        /// <summary>Compares <paramref name="actual"/> with <c>Golden/&lt;name&gt;.txt</c>, line by line.</summary>
        public static void MatchText(string name, string actual, string description = null)
            => MatchText(Default, name, actual, description);

        // ------------------------------------------------------------------------------------------------ entry points

        internal static void Match(Store store, string name, byte[] actual, string description = null)
        {
            ArgumentNullException.ThrowIfNull(actual);
            string path = PathFor(store, name, ".hex");
            string rendered = Comment(description) + RenderBytes(actual);
            if (Record(store, path, name, rendered))
                return;
            byte[] expected = ParseBlocks(File.ReadAllText(path), path, packets: false)[0];
            string difference = DescribeDifference(expected, actual);
            if (difference != null)
                Assert.Fail($"Golden '{name}' differs ({Shown(store, path)}): {difference}{RecordHint}");
        }

        internal static void MatchPackets(Store store, string name, IReadOnlyList<byte[]> actual, string description = null)
        {
            ArgumentNullException.ThrowIfNull(actual);
            string path = PathFor(store, name, ".hex");
            var text = new StringBuilder(Comment(description));
            for (int i = 0; i < actual.Count; i++)
            {
                text.Append($"## packet {i}: {OpcodeLabel(actual[i])}, {actual[i].Length} bytes\n");
                text.Append(RenderBytes(actual[i]));
            }
            if (Record(store, path, name, text.ToString()))
                return;

            List<byte[]> expected = ParseBlocks(File.ReadAllText(path), path, packets: true);
            if (expected.Count != actual.Count)
                Assert.Fail($"Golden '{name}' differs ({Shown(store, path)}): expected {expected.Count} packet(s), got "
                    + $"{actual.Count}.\n  expected: {Labels(expected)}\n  actual:   {Labels(actual)}{RecordHint}");
            for (int i = 0; i < expected.Count; i++)
            {
                string difference = DescribeDifference(expected[i], actual[i]);
                if (difference != null)
                    Assert.Fail($"Golden '{name}' differs ({Shown(store, path)}): packet {i} ({OpcodeLabel(expected[i])}): "
                        + $"{difference}{RecordHint}");
            }
        }

        internal static void MatchText(Store store, string name, string actual, string description = null)
        {
            ArgumentNullException.ThrowIfNull(actual);
            string path = PathFor(store, name, ".txt");
            string normalised = Normalise(actual);
            if (normalised.Length > 0 && !normalised.EndsWith('\n'))
                normalised += "\n";
            // The comment line is part of the file, so it is stripped again before comparing (below).
            if (Record(store, path, name, Comment(description) + normalised))
                return;

            string[] expected = TextLines(File.ReadAllText(path), out int comments);
            string[] got = TextLines(normalised, out _);
            for (int i = 0; i < Math.Max(expected.Length, got.Length); i++)
            {
                string e = i < expected.Length ? expected[i] : null, a = i < got.Length ? got[i] : null;
                // The line number is the golden file's own (its leading comment lines counted), so an editor jumps to it.
                if (e != a)
                    Assert.Fail($"Golden '{name}' differs ({Shown(store, path)}) at line {comments + i + 1} of the file "
                        + $"({expected.Length} compared lines after {comments} comment line(s); got {got.Length} lines):"
                        + $"\n  expected: {e ?? "(end of file)"}\n  actual:   {a ?? "(end of file)"}"
                        + RecordHint);
            }
        }

        private const string RecordHint =
            "\nIf this change is intended (a traced layout fix, not a structural step), re-record with GOLDEN_RECORD=1 "
            + "in a tests-only commit (see LandmarkEmulator.Tests/Support/Golden.cs).";

        // ------------------------------------------------------------------------------------------------ recording

        /// <summary>Names recorded in this process with their content: recording the same name twice with different
        /// output (two tests sharing a name, or an output that changes from run to run) fails instead of letting the
        /// last write win silently.</summary>
        private static readonly Dictionary<string, string> recordedThisRun = new();

        /// <summary>
        /// In record mode writes <paramref name="rendered"/> to <paramref name="path"/> (creating folders; a file whose
        /// text is already equal is left untouched) and returns true: the caller passes. Otherwise returns false when
        /// the golden exists (the caller compares) and fails when it is missing.
        /// </summary>
        private static bool Record(Store store, string path, string name, string rendered)
        {
            if (!store.Record)
            {
                if (!File.Exists(path))
                    Assert.Fail($"Golden '{name}' is missing ({Shown(store, path)}). A normal run never records: run the "
                        + "tests once with GOLDEN_RECORD=1 on a commit that has not changed product code, review the new "
                        + "file and commit it (see LandmarkEmulator.Tests/Support/Golden.cs).");
                return false;
            }

            string key = path.Replace('\\', '/');
            lock (recordedThisRun)
            {
                if (recordedThisRun.TryGetValue(key, out string earlier) && earlier != rendered)
                    Assert.Fail($"Golden '{name}' was recorded twice in this run with different content: two cases share "
                        + "the name, or the output is not deterministic (clock, random numbers, ids, dictionary order).");
                recordedThisRun[key] = rendered;
            }
            bool same = File.Exists(path) && Normalise(File.ReadAllText(path)) == rendered;
            if (!same)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, rendered, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
            Console.WriteLine($"[GOLDEN] {(same ? "unchanged" : "recorded")} {Shown(store, path)}");
            return true;
        }

        // ------------------------------------------------------------------------------------------------ format

        /// <summary>The golden's full path; the name must be a plain relative path (letters, digits, <c>_ - .</c>,
        /// parts separated by <c>/</c>, no <c>..</c>), so a test can never write outside the golden folder.</summary>
        private static string PathFor(Store store, string name, string extension)
        {
            if (string.IsNullOrWhiteSpace(name) || !Regex.IsMatch(name, @"^[A-Za-z0-9_\-]+(\.[A-Za-z0-9_\-]+)*(/[A-Za-z0-9_\-]+(\.[A-Za-z0-9_\-]+)*)*$"))
                throw new ArgumentException($"Golden name '{name}' must be a relative path like \"Area/Case\" "
                    + "(letters, digits, '_', '-', '.', parts separated by '/', no '..').", nameof(name));
            return Path.Combine(store.Root, Path.Combine(name.Split('/'))) + extension;
        }

        /// <summary>The path as shown in messages: relative to the repository when it is inside it.</summary>
        private static string Shown(Store store, string path)
        {
            string relative = Path.GetRelativePath(store.Root, path).Replace('\\', '/');
            return store.Root == Folder ? "LandmarkEmulator.Tests/Golden/" + relative : relative;
        }

        private static string Comment(string description)
            => string.IsNullOrWhiteSpace(description) ? "" : "# " + description.Replace("\r", " ").Replace("\n", " ").Trim() + "\n";

        private static string Normalise(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

        /// <summary>
        /// The non-comment lines of a .txt golden (a trailing newline does not make an extra empty line), and how many
        /// leading comment lines were left out (<paramref name="comments"/>: the first compared line is file line
        /// <c>comments + 1</c>).
        /// </summary>
        private static string[] TextLines(string text, out int comments)
        {
            List<string> lines = Normalise(text).Split('\n').ToList();
            if (lines.Count > 0 && lines[^1].Length == 0)
                lines.RemoveAt(lines.Count - 1);
            // Only leading '#' lines are comments in a text golden: a dump may well contain '#' further down.
            int first = 0;
            while (first < lines.Count && lines[first].StartsWith('#'))
                first++;
            comments = first;
            return lines.Skip(first).ToArray();
        }

        /// <summary>The .hex form of one byte block: <c>OOOOOOOO  XX XX ...</c>, 16 bytes per line, each line ending
        /// in <c>\n</c>.</summary>
        internal static string RenderBytes(byte[] data)
        {
            var text = new StringBuilder();
            for (int offset = 0; offset < data.Length; offset += BytesPerLine)
            {
                text.Append(offset.ToString("X8")).Append("  ");
                int end = Math.Min(offset + BytesPerLine, data.Length);
                for (int i = offset; i < end; i++)
                {
                    if (i > offset)
                        text.Append(' ');
                    text.Append(data[i].ToString("X2"));
                }
                text.Append('\n');
            }
            return text.ToString();
        }

        /// <summary>
        /// Reads a .hex golden back into its byte blocks: one block for a plain golden, one per <c>## packet</c> line for
        /// a packet golden. Every data line's offset must continue its block exactly (a hand-edited file with a lost
        /// or doubled line is reported, not misread).
        /// </summary>
        internal static List<byte[]> ParseBlocks(string text, string path, bool packets)
        {
            var blocks = new List<List<byte>>();
            if (!packets)
                blocks.Add(new List<byte>());
            string[] lines = Normalise(text).Split('\n');
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].TrimEnd();
                if (line.StartsWith("## packet", StringComparison.Ordinal) && packets)
                {
                    blocks.Add(new List<byte>());
                    continue;
                }
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                if (blocks.Count == 0)
                    throw new InvalidDataException($"{path}:{n + 1}: bytes before the first '## packet' line.");
                List<byte> block = blocks[^1];
                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2 || parts[0].Length != 8
                    || !int.TryParse(parts[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int offset))
                    throw new InvalidDataException($"{path}:{n + 1}: expected '<8-digit offset>  <bytes>', got '{line}'.");
                if (offset != block.Count)
                    throw new InvalidDataException($"{path}:{n + 1}: offset {offset:X8} does not follow the previous line "
                        + $"(expected {block.Count:X8}).");
                foreach (string part in parts.Skip(1))
                {
                    if (part.Length != 2 || !byte.TryParse(part, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
                        throw new InvalidDataException($"{path}:{n + 1}: '{part}' is not a hex byte.");
                    block.Add(b);
                }
            }
            return blocks.Select(b => b.ToArray()).ToList();
        }

        // ------------------------------------------------------------------------------------------------ messages

        /// <summary>Null when equal; otherwise the first differing offset, both lengths and a short hex context of both
        /// sides around it (the differing byte in brackets).</summary>
        internal static string DescribeDifference(byte[] expected, byte[] actual)
        {
            int common = Math.Min(expected.Length, actual.Length);
            int at = 0;
            while (at < common && expected[at] == actual[at])
                at++;
            if (at == common && expected.Length == actual.Length)
                return null;
            int from = Math.Max(0, at - ContextBytes);
            return $"first difference at offset 0x{at:X} ({at}); expected {expected.Length} bytes, got {actual.Length}.\n"
                + $"  expected @0x{from:X}: {Context(expected, from, at)}\n"
                + $"  actual   @0x{from:X}: {Context(actual, from, at)}";
        }

        private static string Context(byte[] data, int from, int at)
        {
            var text = new StringBuilder();
            for (int i = from; i < Math.Min(data.Length, at + ContextBytes + 1); i++)
            {
                if (text.Length > 0)
                    text.Append(' ');
                text.Append(i == at ? $"[{data[i]:X2}]" : data[i].ToString("X2"));
            }
            if (at >= data.Length)
                text.Append(text.Length > 0 ? " [end]" : "[end]");
            return text.ToString();
        }

        /// <summary>A packet's opcode as <see cref="ZoneOpcodeCodec.GetOpcode"/> reads it, for block lines and messages.</summary>
        private static string OpcodeLabel(byte[] packet)
        {
            (ZoneMessageOpcode? opcode, int length) = ZoneOpcodeCodec.GetOpcode(packet);
            string head = Convert.ToHexString(packet, 0, Math.Min(packet.Length, Math.Max(length, 2)));
            return opcode == null ? $"unknown opcode {head}" : $"{opcode} (opcode bytes {head})";
        }

        private static string Labels(IReadOnlyList<byte[]> packets)
        {
            const int MaxListed = 12;
            string list = string.Join(", ", packets.Take(MaxListed).Select(p => ZoneOpcodeCodec.GetOpcode(p).Item1?.ToString() ?? "?"));
            return packets.Count > MaxListed ? list + $", ... ({packets.Count - MaxListed} more)" : list.Length == 0 ? "(none)" : list;
        }
    }
}
