// FileDefinitionSource.cs: definition sets read from a folder of definition files (data/definitions), with an
// optional overlay folder whose files win (docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Reads definitions from <see cref="Root"/> (the baseline: <c>data/definitions</c>) and an optional
    /// <see cref="Overlay"/> folder.
    /// <list type="bullet">
    ///   <item>Every <c>*.json</c> below the root, in any sub-folder, is a definition file except the root's
    ///     <c>manifest.json</c>; its <c>"kind"</c> says which kind it belongs to (a file without one is an error).</item>
    ///   <item>The overlay works like the content folder of today's loot tables: a file there with the same relative
    ///     path replaces the baseline file in its place; a file with a new path is added after the baseline files of its
    ///     kind.</item>
    ///   <item>Order of a kind's files: the manifest's list when the manifest has the kind (it must then name exactly
    ///     the kind's baseline files, else the load fails as "manifest out of date"); otherwise by relative path
    ///     (ordinal). A kind added since the manifest was last written loads by path order until it is regenerated.</item>
    ///   <item>The kind's entries are its files' entries in that order; at most one of its files has an envelope.</item>
    ///   <item>The root's <see cref="PendingFolder"/> holds the pending lists of the rework's module lanes (plain text,
    ///     never a definition file): the kinds a lane added that the manifest does not list yet.</item>
    /// </list>
    /// Every call reads the folders again (a reload sees edited files), and a call either returns complete sets or
    /// throws <see cref="DefinitionException"/>.
    /// </summary>
    public sealed class FileDefinitionSource : IDefinitionSource
    {
        /// <summary>One definition file found on disk.</summary>
        private sealed record Found(string RelativePath, string FullPath, bool FromOverlay, bool ReplacesBaseline, string Kind, byte[] Bytes);

        /// <param name="root">The baseline folder (it must exist).</param>
        /// <param name="overlay">An optional folder whose files win; ignored when null or missing.</param>
        /// <param name="kinds">The kinds to read (default: every kind of this project).</param>
        public FileDefinitionSource(string root, string overlay = null, DefinitionKinds kinds = null)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
                throw new DefinitionException($"The definitions folder '{root}' does not exist.");
            Root = System.IO.Path.GetFullPath(root);
            Overlay = string.IsNullOrEmpty(overlay) ? null : System.IO.Path.GetFullPath(overlay);
            Kinds = kinds ?? DefinitionKinds.Default;
        }

        /// <summary>The baseline folder (full path).</summary>
        public string Root { get; }

        /// <summary>The overlay folder (full path), or null.</summary>
        public string Overlay { get; }

        public DefinitionKinds Kinds { get; }

        public string Description => Overlay == null ? $"files {Root}" : $"files {Root} (+ overlay {Overlay})";

        /// <summary>
        /// The folder of the pending lists below the root (rewrite Phase 4 only; docs/refactor-plan.md, "Static data"). A
        /// module lane that adds a definition kind cannot write <c>manifest.json</c>, which every kind shares, so it names
        /// the kind in its own list, <c>pending/&lt;lane&gt;.txt</c>: one kind id per line, blank lines and <c>#</c>
        /// comments skipped. <see cref="Verify"/> accepts a listed kind that the manifest lacks (loading never needed the
        /// manifest for a new kind: it loads in path order). Phase 5 regenerates the manifest and deletes the lists;
        /// from then on a kind that is both listed and in the manifest is reported, so a list cannot outlive its use.
        /// </summary>
        public const string PendingFolder = "pending";

        /// <summary>
        /// The kinds of the pending lists (<see cref="PendingFolder"/>), each with the list that names it
        /// (<c>pending/&lt;lane&gt;.txt</c>); empty without the folder. A kind named a second time is added to
        /// <paramref name="problems"/> (when given) and keeps its first list.
        /// </summary>
        public IReadOnlyDictionary<string, string> PendingKinds(List<string> problems = null)
        {
            var kinds = new SortedDictionary<string, string>(StringComparer.Ordinal);
            string folder = System.IO.Path.Combine(Root, PendingFolder);
            if (!Directory.Exists(folder))
                return kinds;
            foreach (string full in Directory.EnumerateFiles(folder, "*.txt").OrderBy(p => p, StringComparer.Ordinal))
            {
                string list = PendingFolder + "/" + System.IO.Path.GetFileName(full);
                foreach (string line in File.ReadAllLines(full))
                {
                    string kind = line.Trim();
                    if (kind.Length == 0 || kind.StartsWith('#'))
                        continue;
                    if (kinds.TryGetValue(kind, out string first))
                        problems?.Add($"{list}: kind '{kind}' is pending in {first} already");
                    else
                        kinds[kind] = list;
                }
            }
            return kinds;
        }

        /// <summary>The root's manifest, or null when there is none.</summary>
        public DefinitionManifest ReadManifest()
        {
            string path = System.IO.Path.Combine(Root, DefinitionManifest.FileName);
            return File.Exists(path) ? DefinitionManifest.Read(File.ReadAllBytes(path), path) : null;
        }

        public bool Has(string kind) => Scan().Any(f => f.Kind == kind);

        /// <summary>The kinds that have files on disk but are not declared in <see cref="Kinds"/>.</summary>
        public IReadOnlyList<string> UndeclaredKinds()
            => Scan().Select(f => f.Kind).Distinct().Where(k => Kinds.Find(k) == null).OrderBy(k => k, StringComparer.Ordinal).ToList();

        /// <summary>A kind's files (relative paths), in load order.</summary>
        public IReadOnlyList<string> FilesOf(string kind) => Ordered(Scan(), kind, ReadManifest()).Select(f => f.RelativePath).ToList();

        /// <summary>A kind's files, read, in load order.</summary>
        public IReadOnlyList<DefinitionFile> ReadFiles(DefinitionKindInfo kind)
            => Ordered(Scan(), kind.Kind, ReadManifest()).Select(f => DefinitionJson.ReadFile(f.Bytes, kind, f.RelativePath)).ToList();

        public DefinitionSet Load(DefinitionKindInfo kind) => Load(kind, Scan(), ReadManifest());

        /// <summary>The typed set of the kind of <typeparamref name="T"/>.</summary>
        public DefinitionSet<T> Load<T>() where T : class => (DefinitionSet<T>)Load(Kinds.Get<T>());

        public IReadOnlyList<DefinitionSet> LoadAll()
        {
            List<Found> found = Scan();
            DefinitionManifest manifest = ReadManifest();
            var present = found.Select(f => f.Kind).ToHashSet(StringComparer.Ordinal);
            return Kinds.Where(k => present.Contains(k.Kind)).Select(k => Load(k, found, manifest)).ToList();
        }

        /// <summary>
        /// Where the root's manifest no longer matches the files (empty when it is current). Overlay files do not
        /// count: the manifest describes the shipped baseline, so this reads the root only. A kind of a pending list
        /// (<see cref="PendingFolder"/>) may be missing from the manifest; a listed kind that is not declared, or that the
        /// manifest has, is a problem.
        /// </summary>
        public List<string> Verify()
        {
            DefinitionManifest manifest = ReadManifest();
            if (manifest == null)
                return new List<string> { $"no {DefinitionManifest.FileName} in {Root}" };
            var baseline = new FileDefinitionSource(Root, null, Kinds);
            var problems = baseline.UndeclaredKinds().Select(k => $"{k}: files on disk, but no such kind is declared").ToList();
            List<Found> found = baseline.Scan();
            var loaded = new List<(DefinitionSet, IReadOnlyList<string>)>();
            foreach (DefinitionKindInfo kind in Kinds)
            {
                if (!found.Any(f => f.Kind == kind.Kind))
                    continue;
                // The manifest's order where it still names exactly the kind's files (that order is intended); a
                // stale list is a problem of its own, and the kind is then checked in path order.
                DefinitionManifest order = manifest.Kinds.ContainsKey(kind.Kind) ? manifest : null;
                List<Found> files;
                try
                {
                    files = Ordered(found, kind.Kind, order);
                }
                catch (DefinitionException e)
                {
                    problems.Add(e.Message);
                    order = null;
                    files = Ordered(found, kind.Kind, null);
                }
                loaded.Add((baseline.Load(kind, found, order), files.Select(f => f.RelativePath).ToList()));
            }
            IReadOnlyDictionary<string, string> pending = PendingKinds(problems);
            foreach ((string kind, string list) in pending)
            {
                if (Kinds.Find(kind) == null)
                    problems.Add($"{list}: kind '{kind}' is not declared");
                else if (manifest.Kinds.ContainsKey(kind))
                    problems.Add($"{list}: kind '{kind}' is in the manifest now; take it off the list");
            }
            problems.AddRange(manifest.Verify(loaded, pending.Keys.ToList()));
            return problems;
        }

        /// <summary>
        /// A manifest that describes the root's files as they are now (the overlay is not read). The order of a kind's
        /// files (it is the wire order): <paramref name="order"/>'s list when it names the kind (it must name exactly the
        /// kind's files); else the current manifest's order for the files it still lists, followed by the kind's new files
        /// in path order; a kind the current manifest does not have takes path order.
        /// </summary>
        public DefinitionManifest BuildManifest(string baselineVersion, IReadOnlyDictionary<string, IReadOnlyList<string>> order = null)
        {
            var baseline = new FileDefinitionSource(Root, null, Kinds);
            List<Found> found = baseline.Scan();
            DefinitionManifest current = ReadManifest();
            var kinds = new List<(DefinitionSet, IReadOnlyList<string>)>();
            foreach (DefinitionKindInfo kind in Kinds)
            {
                List<string> paths = found.Where(f => f.Kind == kind.Kind).Select(f => f.RelativePath).OrderBy(p => p, StringComparer.Ordinal).ToList();
                if (paths.Count == 0)
                    continue;
                List<string> files;
                if (order != null && order.TryGetValue(kind.Kind, out IReadOnlyList<string> wanted))
                    files = wanted.ToList();
                else if (current != null && current.Kinds.TryGetValue(kind.Kind, out DefinitionManifest.KindEntry listed))
                    files = listed.Files.Where(paths.Contains).Concat(paths.Where(p => !listed.Files.Contains(p, StringComparer.Ordinal))).ToList();
                else
                    files = paths;
                // Load through a one-kind manifest with that order (Ordered refuses a list that is not exactly the files).
                var inOrder = new DefinitionManifest();
                inOrder.Kinds.Add(kind.Kind, new DefinitionManifest.KindEntry { Files = files });
                kinds.Add((baseline.Load(kind, found, inOrder), files));
            }
            return DefinitionManifest.Build(baselineVersion, kinds);
        }

        private DefinitionSet Load(DefinitionKindInfo kind, List<Found> found, DefinitionManifest manifest)
        {
            List<Found> files = Ordered(found, kind.Kind, manifest);
            if (files.Count == 0)
                throw new DefinitionException($"No files of kind '{kind.Kind}' in {Description}.");
            var entries = new List<object>();
            JsonElement envelope = default;
            string envelopeFile = null;
            foreach (Found file in files)
            {
                DefinitionFile read = DefinitionJson.ReadFile(file.Bytes, kind, file.FromOverlay ? "overlay:" + file.RelativePath : file.RelativePath);
                if (read.HasEnvelope)
                {
                    if (envelopeFile != null)
                        throw new DefinitionException($"Kind '{kind.Kind}': both {envelopeFile} and {file.RelativePath} have an envelope; at most one file of a kind has one.");
                    envelope = read.Envelope;
                    envelopeFile = file.RelativePath;
                }
                entries.AddRange(read.Entries);
            }
            try
            {
                return DefinitionSet.Create(kind, entries, envelope);
            }
            catch (DefinitionException e)
            {
                throw new DefinitionException($"{e.Message} (files: {string.Join(", ", files.Select(f => f.RelativePath))})", e);
            }
        }

        /// <summary>A kind's files in load order (see the class comment).</summary>
        private static List<Found> Ordered(List<Found> found, string kind, DefinitionManifest manifest)
        {
            List<Found> ofKind = found.Where(f => f.Kind == kind).ToList();
            List<Found> baseline = ofKind.Where(f => !f.FromOverlay || f.ReplacesBaseline).ToList();
            List<Found> added = ofKind.Where(f => f.FromOverlay && !f.ReplacesBaseline)
                .OrderBy(f => f.RelativePath, StringComparer.Ordinal).ToList();
            if (manifest != null && manifest.Kinds.TryGetValue(kind, out DefinitionManifest.KindEntry listed))
            {
                var byPath = baseline.ToDictionary(f => f.RelativePath, StringComparer.Ordinal);
                List<string> missing = listed.Files.Where(p => !byPath.ContainsKey(p)).ToList();
                List<string> unlisted = byPath.Keys.Where(p => !listed.Files.Contains(p, StringComparer.Ordinal)).OrderBy(p => p, StringComparer.Ordinal).ToList();
                if (missing.Count > 0 || unlisted.Count > 0)
                    throw new DefinitionException($"Kind '{kind}': the manifest is out of date"
                        + (missing.Count > 0 ? $"; it lists {string.Join(", ", missing)}, which is not a '{kind}' file" : "")
                        + (unlisted.Count > 0 ? $"; {string.Join(", ", unlisted)} is not in it" : "")
                        + ". Regenerate the manifest.");
                return listed.Files.Select(p => byPath[p]).Concat(added).ToList();
            }
            return baseline.OrderBy(f => f.RelativePath, StringComparer.Ordinal).Concat(added).ToList();
        }

        /// <summary>Every definition file of the root and the overlay, the overlay's replacing the root's of the same path.</summary>
        private List<Found> Scan()
        {
            var byPath = new Dictionary<string, Found>(StringComparer.Ordinal);
            foreach (Found file in ScanFolder(Root, fromOverlay: false))
                byPath[file.RelativePath] = file;
            if (Overlay != null && Directory.Exists(Overlay))
                foreach (Found file in ScanFolder(Overlay, fromOverlay: true))
                    byPath[file.RelativePath] = file with { ReplacesBaseline = byPath.ContainsKey(file.RelativePath) };
            return byPath.Values.OrderBy(f => f.RelativePath, StringComparer.Ordinal).ToList();
        }

        private static IEnumerable<Found> ScanFolder(string folder, bool fromOverlay)
        {
            foreach (string full in Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
            {
                string relative = System.IO.Path.GetRelativePath(folder, full).Replace('\\', '/');
                if (relative == DefinitionManifest.FileName)
                    continue;
                byte[] bytes = File.ReadAllBytes(full);
                string kind = DefinitionJson.PeekKind(bytes)
                    ?? throw new DefinitionException($"{(fromOverlay ? "overlay:" : "")}{relative}: not a definition file (no \"kind\").");
                yield return new Found(relative, full, fromOverlay, ReplacesBaseline: false, kind, bytes);
            }
        }
    }
}
