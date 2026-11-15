// DefinitionChecks.cs: what `defs verify` checks on a definitions folder, and the manifest it writes (rewrite step S3;
// docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The checks of a definitions folder, each giving a list of problems (empty = fine):
    /// <list type="number">
    ///   <item>the manifest describes the files (<see cref="FileDefinitionSource.Verify"/>: kinds, file order, counts,
    ///     hashes);</item>
    ///   <item>every kind loads strictly, and every entry that is a wire record writes, reads back and writes the same
    ///     bytes, also after a JSON round trip;</item>
    ///   <item>the dumps' bodies can be built from the kinds (<see cref="CapturedDumps.Build"/>);</item>
    ///   <item>with a dump folder: exporting the dumps gives exactly the folder's captured files, and building the
    ///     export gives exactly the dumps (both ways);</item>
    ///   <item>with a schema folder: it holds exactly the generated schemas.</item>
    /// </list>
    /// </summary>
    public static class DefinitionChecks
    {
        /// <summary>All the checks (see the class comment); <paramref name="dumpsFolder"/> and <paramref name="schemasFolder"/> are optional.</summary>
        public static List<string> Verify(FileDefinitionSource source, string dumpsFolder = null, string schemasFolder = null)
        {
            var problems = new List<string>();
            problems.AddRange(source.Verify());
            problems.AddRange(Codecs(source));
            try
            {
                CapturedDumps.Build(source);
            }
            catch (DefinitionException e)
            {
                problems.Add($"build: {e.Message}");
            }
            if (dumpsFolder != null)
                problems.AddRange(AgainstDumps(source, dumpsFolder));
            if (schemasFolder != null)
                problems.AddRange(Schemas(source.Kinds, schemasFolder));
            return problems;
        }

        /// <summary>Every kind loads, and every wire-record entry round-trips through its codec and through JSON.</summary>
        public static List<string> Codecs(FileDefinitionSource source)
        {
            var problems = new List<string>();
            IReadOnlyList<DefinitionSet> sets;
            try
            {
                sets = source.LoadAll();
            }
            catch (DefinitionException e)
            {
                return new List<string> { $"load: {e.Message}" };
            }
            foreach (DefinitionSet set in sets)
            {
                DefinitionKindInfo kind = set.Kind;
                if (!typeof(IZoneRecord).IsAssignableFrom(kind.EntryType))
                    continue;
                int position = 0;
                foreach (object entry in set.UntypedEntries)
                {
                    string problem = RoundTrip((IZoneRecord)entry, kind);
                    if (problem != null)
                        problems.Add($"{kind.Kind}: entry {position} (key {set.Keys[position]}): {problem}");
                    position++;
                }
            }
            return problems;
        }

        /// <summary>Null when the record writes, reads back to the last byte and writes the same bytes, also through JSON.</summary>
        private static string RoundTrip(IZoneRecord record, DefinitionKindInfo kind)
        {
            byte[] bytes;
            try
            {
                bytes = GamePacketWriter.Build(record.Write);
            }
            catch (Exception e) when (e is InvalidOperationException or InvalidDataException or ArgumentException or OverflowException)
            {
                return $"does not encode ({e.Message})";
            }
            var copy = (IZoneRecord)Activator.CreateInstance(kind.EntryType);
            var reader = new GamePacketReader(bytes);
            try
            {
                copy.Read(reader);
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or ArgumentException)
            {
                return $"its bytes do not read back ({e.Message})";
            }
            if (reader.BytesRemaining != 0)
                return $"{reader.BytesRemaining} byte(s) left over when its bytes are read back";
            if (!GamePacketWriter.Build(copy.Write).AsSpan().SequenceEqual(bytes))
                return "its bytes read back write different bytes";
            var viaJson = (IZoneRecord)JsonSerializer.Deserialize(JsonSerializer.Serialize(record, kind.EntryType, kind.JsonOptions), kind.EntryType, kind.JsonOptions);
            return GamePacketWriter.Build(viaJson.Write).AsSpan().SequenceEqual(bytes) ? null : "it writes different bytes after a JSON round trip";
        }

        /// <summary>
        /// Both ways against a dump folder: the export of the dumps equals the folder's files (every exported file, byte
        /// for byte), and the build of that export equals the dumps.
        /// </summary>
        public static List<string> AgainstDumps(FileDefinitionSource source, string dumpsFolder)
        {
            var problems = new List<string>();
            List<CapturedDumps.OutputFile> exported;
            try
            {
                exported = CapturedDumps.Export(dumpsFolder, source.Kinds);
            }
            catch (DefinitionException e)
            {
                return new List<string> { $"export: {e.Message}" };
            }
            foreach (CapturedDumps.OutputFile file in exported)
            {
                string path = System.IO.Path.Combine(source.Root, file.Path);
                if (!File.Exists(path))
                    problems.Add($"{file.Path}: missing (defs export writes it)");
                else if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(file.Bytes))
                    problems.Add($"{file.Path}: differs from what defs export makes of the dumps (re-export, or the codec changed)");
            }

            string scratch = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "lmemu-defs-" + Guid.NewGuid().ToString("N"));
            try
            {
                foreach (CapturedDumps.OutputFile file in exported)
                {
                    string path = System.IO.Path.Combine(scratch, file.Path);
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                    File.WriteAllBytes(path, file.Bytes);
                }
                var built = CapturedDumps.Build(new FileDefinitionSource(scratch, kinds: source.Kinds)).ToDictionary(f => f.Path, f => f.Bytes);
                foreach (CapturedDump dump in CapturedDumps.Dumps)
                {
                    byte[] original = File.ReadAllBytes(System.IO.Path.Combine(dumpsFolder, dump.FileName));
                    if (!built[dump.FileName].AsSpan().SequenceEqual(original))
                        problems.Add($"{dump.FileName}: built from its export, it differs from the dump");
                }
            }
            catch (DefinitionException e)
            {
                problems.Add($"build of the export: {e.Message}");
            }
            finally
            {
                if (Directory.Exists(scratch))
                    Directory.Delete(scratch, recursive: true);
            }
            return problems;
        }

        /// <summary>The schema folder holds exactly the generated schema files, byte for byte.</summary>
        public static List<string> Schemas(DefinitionKinds kinds, string schemasFolder)
        {
            var problems = new List<string>();
            var expected = DefinitionSchemas.All(kinds).ToDictionary(s => s.FileName, s => s.Bytes, StringComparer.Ordinal);
            foreach ((string name, byte[] bytes) in expected.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                string path = System.IO.Path.Combine(schemasFolder, name);
                if (!File.Exists(path))
                    problems.Add($"schemas/{name}: missing (defs schema writes it)");
                else if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                    problems.Add($"schemas/{name}: differs from the generated schema (run defs schema)");
            }
            if (Directory.Exists(schemasFolder))
                foreach (string path in Directory.EnumerateFiles(schemasFolder, "*.schema.json").OrderBy(p => p, StringComparer.Ordinal))
                    if (!expected.ContainsKey(System.IO.Path.GetFileName(path)))
                        problems.Add($"schemas/{System.IO.Path.GetFileName(path)}: no such kind is declared");
            return problems;
        }

        /// <summary>
        /// The manifest <c>defs verify --write-manifest</c> writes: built from the files
        /// (<see cref="FileDefinitionSource.BuildManifest"/>), with <paramref name="baseline"/> as its version when given;
        /// otherwise the current version when no kind changed, else the next counter of today's date
        /// (<c>yyyy-mm-dd.n</c>, from <paramref name="now"/>).
        /// </summary>
        public static DefinitionManifest NextManifest(FileDefinitionSource source, string baseline, DateTime now,
            IReadOnlyDictionary<string, IReadOnlyList<string>> order = null)
        {
            if (baseline != null)
                return source.BuildManifest(baseline, order);
            DefinitionManifest current = source.ReadManifest();
            DefinitionManifest probe = source.BuildManifest(current?.BaselineVersion ?? "", order);
            if (current != null && SameKinds(current, probe))
                return probe;
            string date = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            int counter = 1;
            string previous = current?.BaselineVersion;
            if (previous != null && previous.StartsWith(date + ".", StringComparison.Ordinal)
                && int.TryParse(previous[(date.Length + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out int n))
                counter = n + 1;
            return source.BuildManifest($"{date}.{counter}", order);
        }

        private static bool SameKinds(DefinitionManifest a, DefinitionManifest b)
            => a.Kinds.Count == b.Kinds.Count && a.Kinds.All(k => b.Kinds.TryGetValue(k.Key, out DefinitionManifest.KindEntry other)
                && other.SchemaVersion == k.Value.SchemaVersion && other.Count == k.Value.Count && other.Sha256 == k.Value.Sha256
                && other.Files.SequenceEqual(k.Value.Files, StringComparer.Ordinal));
    }
}
