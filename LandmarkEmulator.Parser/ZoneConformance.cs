// ZoneConformance.cs: the parser's `conformance` verb (rewrite step W3.7; docs/refactor-plan.md "Packet models"): each
// captured zone packet is decoded the parser's way (ZoneDecoding: the registry's new-form models, then the legacy model
// of its opcode), written again by that model (ZonePacket / ZoneWire: the header the registry gives it, then the model's
// Write) and compared with the captured bytes. A packet its model does not give back byte for byte is a conformance
// mismatch. The verb lists mismatches and never fixes them: a layout fix is a step of its own, traced in the client.

namespace LandmarkEmulator.Parser
{
    /// <summary>What re-encoding one captured zone packet gave (<see cref="ZoneConformance.Check"/>).</summary>
    public enum ConformanceOutcome
    {
        /// <summary>The model wrote the captured bytes back exactly.</summary>
        Match,
        /// <summary>The model read the packet, but its bytes differ from the capture's.</summary>
        Mismatch,
        /// <summary>The model's Read threw.</summary>
        ReadFailed,
        /// <summary>The model read the packet, but it has no Write, its Write threw, or no registry knows its header.</summary>
        WriteFailed,
        /// <summary>The opcode is known, but no model reads it in this direction.</summary>
        NoModel,
        /// <summary>Neither a family model nor the opcode codec knows the packet.</summary>
        UnknownOpcode,
    }

    /// <summary>
    /// One captured packet's conformance: where it came from (<paramref name="Source"/>: a dump's file name, or a
    /// capture's file name and frame), its direction, its opcode as the parser logs it, the model that read it (null
    /// when none did), the outcome and its detail (the first difference, or the read / write error).
    /// </summary>
    public sealed record ConformanceResult(string Source, bool FromClient, string Opcode, string Model,
        ConformanceOutcome Outcome, string Detail)
    {
        /// <summary>The direction as the report shows it.</summary>
        public string Direction => FromClient ? "C>S" : "S>C";

        /// <summary>The model as the report shows it.</summary>
        public string ModelName => Model ?? "-";
    }

    /// <summary>
    /// Decodes a captured zone packet, writes it again with the same model and compares (see the file header). The
    /// dumps of <c>LandmarkEmulator.Tests/Data/PacketDumps</c> are whole server packets; the parser's own dumps
    /// (<c>parse</c>'s <c>bins/</c>) carry their direction in the name (<c>NNNN_C_…</c> is a client packet), and a
    /// capture file runs through <see cref="CaptureSessionParser"/>, both directions.
    /// </summary>
    public static class ZoneConformance
    {
        /// <summary>How many bytes of each side a mismatch line shows from its first difference.</summary>
        public const int ShownBytes = 8;

        /// <summary>
        /// The conformance of one whole zone packet (header and body), read as <paramref name="fromClient"/> says.
        /// <paramref name="registry"/>: the new-form models (tests use their own; null is the protocol's); the legacy
        /// models are always the protocol project's, as in <see cref="ZoneDecoding"/>.
        /// </summary>
        public static ConformanceResult Check(string source, byte[] data, bool fromClient, ZoneMessageRegistry registry = null)
        {
            (ZoneMessageOpcode? opcode, int offset) = ZoneOpcodeCodec.GetOpcode(data);
            string opcodeText = OpcodeText(data, opcode);
            ConformanceResult Result(string model, ConformanceOutcome outcome, string detail = null)
                => new(source, fromClient, opcodeText, model, outcome, detail);

            IReadable message;
            try
            {
                message = registry == null
                    ? ZoneDecoding.Decode(data, fromClient, opcode, offset)
                    : ZoneDecoding.Decode(registry, data, fromClient, opcode, offset);
            }
            catch (Exception ex)
            {
                return Result(ModelOf(data, fromClient, opcode, registry), ConformanceOutcome.ReadFailed, Error(ex));
            }
            if (message == null)
                return Result(null, opcode.HasValue ? ConformanceOutcome.NoModel : ConformanceOutcome.UnknownOpcode);

            string model = message.GetType().Name;
            if (message is not IWritable writable)
                return Result(model, ConformanceOutcome.WriteFailed, "the model has no Write");
            byte[] written;
            try
            {
                if (!ZonePacket.TryOf(writable, out ZonePacket packet, registry ?? ZoneMessageRegistry.Default)
                    && (registry == null || !ZonePacket.TryOf(writable, out packet, ZoneMessageRegistry.Default)))
                    return Result(model, ConformanceOutcome.WriteFailed, "no registry knows the model's header");
                written = ZoneWire.Encode(packet);
            }
            catch (Exception ex)
            {
                return Result(model, ConformanceOutcome.WriteFailed, Error(ex));
            }
            string difference = Difference(data, written);
            return difference == null
                ? Result(model, ConformanceOutcome.Match, $"{data.Length} bytes")
                : Result(model, ConformanceOutcome.Mismatch, difference);
        }

        /// <summary>
        /// Where <paramref name="written"/> first differs from <paramref name="captured"/>, as one line; null when they
        /// are the same bytes.
        /// </summary>
        public static string Difference(byte[] captured, byte[] written)
        {
            int common = Math.Min(captured.Length, written.Length);
            int at = 0;
            while (at < common && captured[at] == written[at])
                at++;
            if (at == common && captured.Length == written.Length)
                return null;
            string lengths = $"captured {captured.Length} bytes, written {written.Length}";
            if (at == common)
                return captured.Length > written.Length
                    ? $"{lengths}: the written bytes are the capture's first {written.Length} (not written: {Hex(captured, at)})"
                    : $"{lengths}: the capture is the written bytes' first {captured.Length} (written after it: {Hex(written, at)})";
            return $"{lengths}: first difference at byte {at}: captured {Hex(captured, at)}, written {Hex(written, at)}";
        }

        /// <summary>
        /// The conformance of every file of a dump folder (or of the one file), each a whole zone packet, in file-name
        /// order: a server packet unless the name is a client dump of <c>parse</c> (<see cref="IsClientDump"/>).
        /// </summary>
        public static List<ConformanceResult> CheckDumps(string path, ZoneMessageRegistry registry = null)
            => DumpFiles(path).Select(f => Check(Path.GetFileName(f), File.ReadAllBytes(f), IsClientDump(Path.GetFileName(f)), registry))
                .ToList();

        /// <summary>
        /// The dumps of <paramref name="path"/>: the file itself, or a folder's files in file-name order, without the
        /// capture files (<see cref="CaptureExtensions"/>, read through the session parser instead) and the text files
        /// <c>parse</c> writes next to its dumps (<see cref="TextExtensions"/>). Nothing for a path that does not exist.
        /// </summary>
        public static List<string> DumpFiles(string path)
        {
            if (File.Exists(path))
                return IsCapture(path) ? new List<string>() : new List<string> { path };
            if (!Directory.Exists(path))
                return new List<string>();
            return Directory.GetFiles(path)
                .Where(f => !IsCapture(f) && !TextExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(Path.GetFileName, StringComparer.Ordinal).ToList();
        }

        /// <summary>The capture files' extensions (what <c>parse</c> reads).</summary>
        public static readonly string[] CaptureExtensions = { ".pcap", ".pcapng" };

        /// <summary>The extensions of the files <c>parse</c> writes next to its dumps (index, summaries, notes).</summary>
        public static readonly string[] TextExtensions = { ".csv", ".json", ".md", ".txt" };

        /// <summary>A capture file (by its extension).</summary>
        public static bool IsCapture(string path) => CaptureExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

        /// <summary>A dump <c>parse</c> wrote for a client packet: <c>NNNN_C_&lt;opcode&gt;…</c> (CaptureSessionParser.DumpBin).</summary>
        public static bool IsClientDump(string fileName)
        {
            int digits = 0;
            while (digits < fileName.Length && char.IsAsciiDigit(fileName[digits]))
                digits++;
            return digits > 0 && fileName.AsSpan(digits).StartsWith("_C_", StringComparison.Ordinal);
        }

        /// <summary>
        /// The report: a summary line per (direction, opcode, model, outcome) with its packet count, sorted, then every
        /// packet that is not a match with its detail (at most <paramref name="listedPerGroup"/> of each summary line,
        /// the rest counted), then the totals.
        /// </summary>
        public static string Report(IReadOnlyCollection<ConformanceResult> results, int listedPerGroup = int.MaxValue)
        {
            var text = new StringBuilder();
            var groups = results
                .GroupBy(r => (r.Direction, r.Opcode, Model: r.ModelName, r.Outcome))
                .OrderBy(g => g.Key.Direction, StringComparer.Ordinal).ThenBy(g => g.Key.Opcode, StringComparer.Ordinal)
                .ThenBy(g => g.Key.Model, StringComparer.Ordinal).ThenBy(g => g.Key.Outcome)
                .ToList();
            text.Append("== Summary (direction | opcode | model | outcome | packets)\n");
            foreach (var g in groups)
                text.Append($"{g.Key.Direction} | {g.Key.Opcode} | {g.Key.Model} | {Name(g.Key.Outcome)} | {g.Count()}\n");
            text.Append("== Not reproduced (direction | opcode | model | outcome | source | detail)\n");
            foreach (var g in groups.Where(g => g.Key.Outcome != ConformanceOutcome.Match))
            {
                foreach (ConformanceResult r in g.Take(listedPerGroup))
                    text.Append($"{r.Direction} | {r.Opcode} | {r.ModelName} | {Name(r.Outcome)} | {r.Source} | {r.Detail ?? "-"}\n");
                int more = g.Count() - Math.Min(g.Count(), listedPerGroup);
                if (more > 0)
                    text.Append($"{g.Key.Direction} | {g.Key.Opcode} | {g.Key.Model} | {Name(g.Key.Outcome)} | ({more} more)\n");
            }
            text.Append("== Totals\n");
            foreach (ConformanceOutcome outcome in Enum.GetValues<ConformanceOutcome>())
                text.Append($"{Name(outcome)}: {results.Count(r => r.Outcome == outcome)}\n");
            return text.ToString();
        }

        /// <summary>The outcome as the report writes it (lower case, words split: "read failed").</summary>
        public static string Name(ConformanceOutcome outcome) => outcome switch
        {
            ConformanceOutcome.ReadFailed => "read failed",
            ConformanceOutcome.WriteFailed => "write failed",
            ConformanceOutcome.NoModel => "no model",
            ConformanceOutcome.UnknownOpcode => "unknown opcode",
            _ => outcome.ToString().ToLowerInvariant(),
        };

        /// <summary>The opcode as the parser's packet log shows it, or the first wire bytes when the codec does not know it.</summary>
        private static string OpcodeText(byte[] data, ZoneMessageOpcode? opcode)
            => opcode.HasValue ? $"{opcode} (0x{(uint)opcode.Value:X8})"
                : $"unknown ({Hex(data, 0, Math.Min(4, data.Length))})";

        /// <summary>The model a packet whose Read threw was read by (the registry's class for its family and sub, else
        /// the legacy model of its opcode), for the report.</summary>
        private static string ModelOf(byte[] data, bool fromClient, ZoneMessageOpcode? opcode, ZoneMessageRegistry registry)
        {
            registry ??= ZoneMessageRegistry.Default;
            if (data.Length >= 2 && registry.Families.TryGetValue((ZoneBase)(data[0] | data[1] << 8), out ZoneFamily family)
                && family.TryReadHeader(data, out uint sub, out _)
                && registry.TryGetModel(new ZoneMessageKey(family.Base, family.Width == SubWidth.None ? null : sub,
                    fromClient ? LandmarkEmulator.Protocol.Zone.Direction.ToServer : LandmarkEmulator.Protocol.Zone.Direction.ToClient), out Type type))
                return type.Name;
            return opcode is ZoneMessageOpcode legacy
                && ZoneMessageRegistry.Default.LegacyFactories.TryGetValue(legacy, out ZoneMessageRegistry.LegacyEntry entry)
                ? entry.Factory().GetType().Name : null;
        }

        private static string Error(Exception ex) => $"{ex.GetType().Name}: {ex.Message}";

        private static string Hex(byte[] data, int at) => Hex(data, at, Math.Min(ShownBytes, data.Length - at));

        private static string Hex(byte[] data, int at, int count)
            => count == 0 ? "(none)" : BitConverter.ToString(data, at, count).Replace('-', ' ');
    }
}
