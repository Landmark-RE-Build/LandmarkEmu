namespace LandmarkEmulator.Tests.Definitions.Library
{
    /// <summary>
    /// Loading definitions from a folder (FileDefinitionSource, rewrite step S1): kinds spread over several files, the
    /// manifest's file order (the wire order) and its staleness check, the overlay folder whose files win, and the
    /// manifest written from the files and verified against them. Each test works in its own scratch folder.
    /// </summary>
    public sealed class FileDefinitionSourceTests
    {
        private static readonly DefinitionKinds Kinds = DefinitionKinds.Of(typeof(TestItem), typeof(TestNamed));
        private static DefinitionKindInfo Items => Kinds.Get<TestItem>();

        /// <summary>A scratch folder, removed afterwards.</summary>
        private sealed class Scratch : IDisposable
        {
            public Scratch() => Directory.CreateDirectory(Root = Path.Combine(Path.GetTempPath(), "lmemu-defs-" + Guid.NewGuid().ToString("N")));

            public string Root { get; }

            public string Sub(string name)
            {
                string path = Path.Combine(Root, name);
                Directory.CreateDirectory(path);
                return path;
            }

            public void Dispose()
            {
                try
                {
                    Directory.Delete(Root, recursive: true);
                }
                catch (IOException)
                {
                }
            }
        }

        private static void WriteItems(string folder, string relative, JsonElement envelope = default, params uint[] ids)
        {
            string path = Path.Combine(folder, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var file = new DefinitionFile
            {
                SchemaVersion = 1,
                Envelope = envelope,
                Entries = ids.Select(id => (object)new TestItem { Id = id, Model = "m" + id }).ToList(),
            };
            File.WriteAllBytes(path, DefinitionJson.WriteFile(file, Items));
        }

        private static void WriteNamed(string folder, string relative, params string[] names)
        {
            string path = Path.Combine(folder, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var file = new DefinitionFile { SchemaVersion = 2, Entries = names.Select(n => (object)new TestNamed { Name = n, Value = n.Length }).ToList() };
            File.WriteAllBytes(path, DefinitionJson.WriteFile(file, Kinds.Get<TestNamed>()));
        }

        private static uint[] Ids(DefinitionSet set) => ((DefinitionSet<TestItem>)set).Select(i => i.Id).ToArray();

        [Fact]
        public void AKindOverSeveralFiles_LoadsInPathOrder_WithoutAManifest()
        {
            using var scratch = new Scratch();
            WriteItems(scratch.Root, "items/server.json", default, 900, 901);
            WriteItems(scratch.Root, "items/captured.json", default, 30, 10);
            WriteNamed(scratch.Root, "npcs/herbalist.json", "herbalist");
            var source = new FileDefinitionSource(scratch.Root, kinds: Kinds);
            Assert.Equal(new uint[] { 30, 10, 900, 901 }, Ids(source.Load(Items)));
            Assert.Equal(new[] { "items/captured.json", "items/server.json" }, source.FilesOf("test-items").ToArray());
            Assert.True(source.Has("test-items"));
            Assert.False(source.Has("test-floats"));
            Assert.Null(source.ReadManifest());
            DefinitionSet<TestNamed> named = source.Load<TestNamed>();
            Assert.Equal(2, named.SchemaVersion);
            Assert.Equal("herbalist", named.Get("herbalist").Name);
            Assert.Equal(new[] { "test-items", "test-named" }, source.LoadAll().Select(s => s.Kind.Kind).ToArray());
            Assert.Contains(scratch.Root, source.Description);
        }

        [Fact]
        public void TheManifest_GivesTheFileOrder_AndIsCheckedAgainstTheFiles()
        {
            using var scratch = new Scratch();
            WriteItems(scratch.Root, "items/a.json", default, 1);
            WriteItems(scratch.Root, "items/b.json", default, 2);
            var manifest = new DefinitionManifest { BaselineVersion = "2026-11-12.1" };
            manifest.Kinds["test-items"] = new DefinitionManifest.KindEntry { SchemaVersion = 1, Files = { "items/b.json", "items/a.json" } };
            File.WriteAllBytes(Path.Combine(scratch.Root, "manifest.json"), manifest.Write());
            var source = new FileDefinitionSource(scratch.Root, kinds: Kinds);
            Assert.Equal(new uint[] { 2, 1 }, Ids(source.Load(Items)));                 // the manifest's order, not the path order

            WriteItems(scratch.Root, "items/c.json", default, 3);                          // a file the manifest does not name
            Assert.Contains("items/c.json is not in it", Assert.Throws<DefinitionException>(() => source.Load(Items)).Message);
            File.Delete(Path.Combine(scratch.Root, "items", "c.json"));
            File.Delete(Path.Combine(scratch.Root, "items", "a.json"));                     // a file the manifest names is gone
            Assert.Contains("it lists items/a.json", Assert.Throws<DefinitionException>(() => source.Load(Items)).Message);
        }

        [Fact]
        public void TheOverlay_ReplacesAFileInItsPlace_AndAddsNewFilesAfterTheBaseline()
        {
            using var scratch = new Scratch();
            string root = scratch.Sub("baseline");
            string overlay = scratch.Sub("overlay");
            WriteItems(root, "items/a.json", default, 1, 2);
            WriteItems(root, "items/b.json", default, 3);
            WriteItems(overlay, "items/a.json", default, 10);        // replaces a.json
            WriteItems(overlay, "items/0-extra.json", default, 20);  // new: after the baseline files, whatever its name
            var source = new FileDefinitionSource(root, overlay, Kinds);
            Assert.Equal(new uint[] { 10, 3, 20 }, Ids(source.Load(Items)));
            Assert.Equal(new[] { "items/a.json", "items/b.json", "items/0-extra.json" }, source.FilesOf("test-items").ToArray());
            Assert.Contains("overlay", source.Description);
            // A missing overlay folder is no overlay.
            Assert.Equal(new uint[] { 1, 2, 3 }, Ids(new FileDefinitionSource(root, Path.Combine(scratch.Root, "none"), Kinds).Load(Items)));
            // Keys stay unique over the files.
            WriteItems(overlay, "items/dup.json", default, 3);
            Assert.Contains("duplicate keys", Assert.Throws<DefinitionException>(() => source.Load(Items)).Message);
        }

        [Fact]
        public void OneFilePerKind_MayHaveTheEnvelope()
        {
            using var scratch = new Scratch();
            JsonElement envelope = DefinitionJson.EnvelopeOf(new TestEnvelope { CapturedGuid = 5, Flag = 1 });
            WriteItems(scratch.Root, "items/a.json", envelope, 1);
            WriteItems(scratch.Root, "items/b.json", default, 2);
            var source = new FileDefinitionSource(scratch.Root, kinds: Kinds);
            DefinitionSet set = source.Load(Items);
            Assert.Equal(5ul, set.GetEnvelope<TestEnvelope>().CapturedGuid);
            WriteItems(scratch.Root, "items/b.json", envelope, 2);
            Assert.Contains("at most one file of a kind has one", Assert.Throws<DefinitionException>(() => source.Load(Items)).Message);
        }

        [Fact]
        public void FilesThatAreNotDefinitions_OrOfUndeclaredKinds_AreReported()
        {
            using var scratch = new Scratch();
            WriteItems(scratch.Root, "items/a.json", default, 1);
            File.WriteAllText(Path.Combine(scratch.Root, "other.json"), "{\"kind\":\"test-unknown\",\"schemaVersion\":1,\"entries\":[]}");
            var source = new FileDefinitionSource(scratch.Root, kinds: Kinds);
            Assert.Equal(new[] { "test-unknown" }, source.UndeclaredKinds().ToArray());
            Assert.Equal(new[] { "test-items" }, source.LoadAll().Select(s => s.Kind.Kind).ToArray());
            File.WriteAllText(Path.Combine(scratch.Root, "notes.json"), "{\"hello\":1}");
            Assert.Contains("notes.json: not a definition file", Assert.Throws<DefinitionException>(() => source.LoadAll()).Message);
            Assert.Throws<DefinitionException>(() => new FileDefinitionSource(Path.Combine(scratch.Root, "missing"), kinds: Kinds));
        }

        [Fact]
        public void AManifestBuiltFromTheFiles_VerifiesClean_UntilAFileChanges()
        {
            using var scratch = new Scratch();
            WriteItems(scratch.Root, "items/b.json", default, 2);
            WriteItems(scratch.Root, "items/a.json", default, 1);
            WriteNamed(scratch.Root, "named.json", "x", "yy");
            var source = new FileDefinitionSource(scratch.Root, kinds: Kinds);
            Assert.Equal(new[] { "no manifest.json in " + source.Root }, source.Verify().ToArray());

            DefinitionManifest manifest = source.BuildManifest("2026-11-12.1");
            byte[] bytes = manifest.Write();
            File.WriteAllBytes(Path.Combine(scratch.Root, "manifest.json"), bytes);
            Assert.Empty(source.Verify());
            DefinitionManifest read = source.ReadManifest();
            Assert.Equal(bytes, read.Write());                                                // written the same way again
            Assert.Equal("2026-11-12.1", read.BaselineVersion);
            Assert.Equal(new[] { "test-items", "test-named" }, read.Kinds.Keys.ToArray());
            Assert.Equal(2, read.Kinds["test-items"].Count);
            Assert.Equal(source.Load(Items).Hash, read.Kinds["test-items"].Sha256);
            string text = Encoding.UTF8.GetString(bytes);
            Assert.False(text.Contains('\r'), "LF line endings");
            Assert.True(text.EndsWith("}\n", StringComparison.Ordinal));
            Assert.Contains("\"formatVersion\": 1", text);

            // A hand-reordered manifest is kept by a rebuild (its order is the wire order).
            read.Kinds["test-items"].Files.Reverse();
            File.WriteAllBytes(Path.Combine(scratch.Root, "manifest.json"), read.Write());
            Assert.Equal(new[] { "items/b.json", "items/a.json" }, source.BuildManifest("2026-11-12.2").Kinds["test-items"].Files.ToArray());
            Assert.Contains("hash", string.Join("\n", source.Verify()));                         // reordered entries hash differently

            // Data changes show; a changed remark does not.
            File.WriteAllBytes(Path.Combine(scratch.Root, "manifest.json"), source.BuildManifest("2026-11-12.3").Write());
            Assert.Empty(source.Verify());
            string named = Path.Combine(scratch.Root, "named.json");
            File.WriteAllText(named, File.ReadAllText(named).Replace("\"meta\": {}", "\"meta\": {\"notes\":\"reworded\"}"));
            Assert.Empty(source.Verify());
            WriteNamed(scratch.Root, "named.json", "x", "yy", "zzz");
            List<string> problems = source.Verify();
            Assert.Contains(problems, p => p.StartsWith("test-named: 3 entries, manifest says 2", StringComparison.Ordinal));
            Assert.Contains(problems, p => p.StartsWith("test-named: hash ", StringComparison.Ordinal));
        }

        /// <summary>
        /// A module lane's new kind (pre-Phase-4 fixups): without the manifest, which the lanes do not write, the check
        /// fails; named on the lane's pending list it passes and the kind loads; once the manifest has it (Phase 5), the
        /// list must go. A list that names an undeclared kind, or a kind another list names, is reported.
        /// </summary>
        [Fact]
        public void APendingList_AcceptsANewKind_UntilTheManifestHasIt()
        {
            using var scratch = new Scratch();
            WriteItems(scratch.Root, "items/a.json", default, 1);
            var source = new FileDefinitionSource(scratch.Root, kinds: Kinds);
            File.WriteAllBytes(Path.Combine(scratch.Root, "manifest.json"), source.BuildManifest("2026-11-13.1").Write());
            Assert.Empty(source.Verify());
            Assert.Empty(source.PendingKinds());

            // A lane adds the kind test-named: its file, but no manifest entry.
            WriteNamed(scratch.Root, "lanes/named.json", "x", "yy");
            Assert.Equal(new[] { "test-named: not in the manifest" }, source.Verify().ToArray());

            // Its pending list.
            string pending = scratch.Sub(FileDefinitionSource.PendingFolder);
            File.WriteAllText(Path.Combine(pending, "L5.txt"), "# L5's new kinds\n\ntest-named\n");
            Assert.Equal(new[] { "test-named" }, source.PendingKinds().Keys.ToArray());
            Assert.Equal("pending/L5.txt", source.PendingKinds()["test-named"]);
            Assert.Empty(source.Verify());
            Assert.Equal(2, source.Load<TestNamed>().Count);                                // loads in path order
            Assert.Equal(new[] { "test-items", "test-named" }, source.LoadAll().Select(s => s.Kind.Kind).ToArray());
            Assert.Equal(1, Ids(source.Load(Items)).Length);                               // the listed kinds unchanged

            // A list naming an undeclared kind, or a kind that another list names.
            File.WriteAllText(Path.Combine(pending, "L3.txt"), "test-named\ntest-nothing\n");
            Assert.Equal(new[]
            {
                "pending/L5.txt: kind 'test-named' is pending in pending/L3.txt already",
                "pending/L3.txt: kind 'test-nothing' is not declared",
            }, source.Verify().ToArray());
            File.Delete(Path.Combine(pending, "L3.txt"));

            // Phase 5: the manifest is regenerated; the list must go.
            File.WriteAllBytes(Path.Combine(scratch.Root, "manifest.json"), source.BuildManifest("2026-11-13.2").Write());
            Assert.Equal(new[] { "pending/L5.txt: kind 'test-named' is in the manifest now; take it off the list" }, source.Verify().ToArray());
            File.Delete(Path.Combine(pending, "L5.txt"));
            Assert.Empty(source.Verify());
        }

        [Fact]
        public void AManifest_OfAnotherFormat_IsRefused()
        {
            Assert.Throws<DefinitionException>(() => DefinitionManifest.Read(Encoding.UTF8.GetBytes("{\"formatVersion\":2,\"kinds\":{}}")));
            Assert.Throws<DefinitionException>(() => DefinitionManifest.Read(Encoding.UTF8.GetBytes("{\"formatVersion\":1,\"kinds\":{\"x\":{\"files\":[]}}}")));
            Assert.Throws<DefinitionException>(() => DefinitionManifest.Read(Encoding.UTF8.GetBytes("{\"formatVersion\":1,\"unknown\":1}")));
        }
    }
}
