// CapturedDefinitionsTests.cs: the definition files made from the replayed packet dumps (data/definitions, rewrite step
// S3; docs/refactor-plan.md, "Static data"): export and build give the dumps back byte for byte, the committed files are
// the export of the shipped dumps, and the folder verifies (manifest, codecs, schemas).

namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// <see cref="CapturedDumps"/>, <see cref="DefinitionChecks"/> and the committed <c>data/definitions</c> /
    /// <c>data/schemas</c>. The dumps are the replayed live captures in the checkout
    /// (<c>LandmarkEmulator.Tests/Data/PacketDumps</c>, <see cref="PacketDumps"/>; until S5 the server shipped them); no
    /// client file is read. Scratch folders go under the temp folder and are removed afterwards.
    /// </summary>
    public sealed class CapturedDefinitionsTests
    {
        private static string Dumps => PacketDumps.Folder;

        private static string Committed => Repo.PathOf("data", "definitions");

        private static string CommittedSchemas => Repo.PathOf("data", "schemas");

        /// <summary>A scratch folder, removed afterwards.</summary>
        internal sealed class Scratch : IDisposable
        {
            public Scratch() => Directory.CreateDirectory(Root = Path.Combine(Path.GetTempPath(), "lmemu-defs-" + Guid.NewGuid().ToString("N")));

            public string Root { get; }

            public string Sub(string name)
            {
                string path = Path.Combine(Root, name);
                Directory.CreateDirectory(path);
                return path;
            }

            /// <summary>Writes export output (or any definition files) under <paramref name="folder"/>.</summary>
            public static void Save(string folder, IEnumerable<CapturedDumps.OutputFile> files)
            {
                foreach (CapturedDumps.OutputFile file in files)
                {
                    string path = Path.Combine(folder, file.Path);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path, file.Bytes);
                }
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

        // ---- the proof of the step: build(export(dump)) == dump --------------------------------------------------

        [Fact]
        public void ExportThenBuild_GivesEveryDumpBack_ByteForByte()
        {
            using var scratch = new Scratch();
            string definitions = scratch.Sub("definitions");
            Scratch.Save(definitions, CapturedDumps.Export(Dumps));

            List<CapturedDumps.OutputFile> built = CapturedDumps.Build(new FileDefinitionSource(definitions));
            Assert.Equal(CapturedDumps.Built.Select(d => d.FileName), built.Select(f => f.Path));
            foreach (CapturedDump dump in CapturedDumps.Dumps)
            {
                byte[] original = File.ReadAllBytes(Path.Combine(Dumps, dump.FileName));
                byte[] made = built.Single(f => f.Path == dump.FileName).Bytes;
                Assert.True(original.AsSpan().SequenceEqual(made), $"{dump.FileName}: built from its export, {made.Length} bytes, the dump {original.Length}");
            }
            // The item class list is not a dump: the server's literal, ReferenceData sub 1 with an empty list.
            Assert.Equal(Convert.FromHexString("2F00010000000000"), built.Single(f => f.Path == CapturedDumps.ItemClasses.FileName).Bytes);
        }

        [Fact]
        public void TheCommittedCapturedFiles_AreTheExportOfTheShippedDumps()
        {
            foreach (CapturedDumps.OutputFile file in CapturedDumps.Export(Dumps))
            {
                string path = Path.Combine(Committed, file.Path);
                Assert.True(File.Exists(path), $"data/definitions/{file.Path} is missing (run the parser's defs export)");
                Assert.True(File.ReadAllBytes(path).AsSpan().SequenceEqual(file.Bytes),
                    $"data/definitions/{file.Path} is not the export of the shipped dumps (run the parser's defs export)");
            }
        }

        [Fact]
        public void TheShippedDumps_AreTheRepositorysDumps()
        {
            // The test copy of the dumps is the build's copy of the server's folder: the export above reads what ships.
            foreach (CapturedDump dump in CapturedDumps.Dumps)
                Assert.Equal(File.ReadAllBytes(PacketDumps.PathOf(dump.FileName)),
                    File.ReadAllBytes(Path.Combine(Dumps, dump.FileName)));
        }

        [Fact]
        public void TheCommittedDefinitions_Verify_AgainstTheManifestTheCodecsTheDumpsAndTheSchemas()
        {
            List<string> problems = DefinitionChecks.Verify(new FileDefinitionSource(Committed), Dumps, CommittedSchemas);
            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }

        // ---- what the files hold ---------------------------------------------------------------------------------

        [Fact]
        public void TheKinds_AndTheirCapturedCounts()
        {
            // The kinds of the manifest: every declared kind except those still on a lane's pending list
            // (FileDefinitionSource.PendingFolder; Phase 5 core step 4 regenerated the manifest, so none is pending now),
            // the captured kinds among them.
            var committed = new FileDefinitionSource(Committed);
            IReadOnlyDictionary<string, string> pending = committed.PendingKinds();
            Assert.Equal(DefinitionKinds.Default.Select(k => k.Kind).Where(k => !pending.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal),
                committed.ReadManifest().Kinds.Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.True(committed.ReadManifest().Kinds.Keys.ToHashSet().IsSupersetOf(new[]
            {
                "achievements", "item-categories", "item-category-group-links", "item-category-groups", "item-classes", "items",
                "profile-definitions", "prop-base", "prop-tint-groups", "prop-tints",
            }), "the captured kinds are in the manifest");

            using var scratch = new Scratch();
            Scratch.Save(scratch.Root, CapturedDumps.Export(Dumps));
            var source = new FileDefinitionSource(scratch.Root);
            Assert.Equal(2885, source.Load<ItemDefinitionRecord>().Count);
            Assert.Equal(898, source.Load<AchievementRecord>().Count);
            Assert.Equal(1982, source.Load<PropBaseEntry>().Count);
            Assert.Equal(1, source.Load<PropTintGroup>().Count);
            Assert.Equal(59, source.Load<PropTintValue>().Count);
            Assert.Equal(158, source.Load<ItemCategoryDefinition>().Count);
            Assert.Equal(52, source.Load<ItemCategoryGroupDefinition>().Count);
            Assert.Equal(158, source.Load<ItemCategoryGroupLink>().Count);
            Assert.Equal(0, source.Load<ItemClassDefinition>().Count);
            DefinitionSet<ProfileDefinitionsBody> profiles = source.Load<ProfileDefinitionsBody>();
            Assert.Equal("218", Assert.Single(profiles.Keys));
            Assert.Equal(22_236, profiles[0].RawRecords.Length);

            // The envelopes: the reply headers as captured (the u64 both captures share, OPEN-LEADS L163).
            PropReplyEnvelope props = source.Load<PropBaseEntry>().GetEnvelope<PropReplyEnvelope>();
            PropReplyEnvelope tints = source.Load<PropTintValue>().GetEnvelope<PropReplyEnvelope>();
            Assert.Equal(0x4B561BAE72200691UL, props.PlayerGuid);
            Assert.Equal(props.PlayerGuid, tints.PlayerGuid);
            Assert.True(props.Success && tints.Success);
            Assert.Empty(source.Load<PropTintGroup>().Envelope.EnumerateObject());   // the palette's header is on the tints
        }

        [Fact]
        public void TheBlockCacheFile_HoldsTheCapturedBlockOfEveryCapturedRecord()
        {
            ItemDefinitionBlockCache cache = ItemBlockCacheFile.ReadFrom(Committed);
            Assert.NotNull(cache);
            Assert.Equal(2885, cache.Count);
            DefinitionSet<ItemDefinitionRecord> items = new FileDefinitionSource(Committed).Load<ItemDefinitionRecord>();
            Assert.All(items.InOrder.Take(2885), r => Assert.True(cache.TryGet(r.ToBytes(), out _), $"item {r.Id} has no captured block"));

            // The file is the captured entries back to back: the dump's list without its sub, size and count.
            byte[] dump = File.ReadAllBytes(Path.Combine(Dumps, CapturedDumps.Items.FileName));
            Assert.Equal(dump.AsSpan(12).ToArray(), File.ReadAllBytes(Path.Combine(Committed, ItemBlockCacheFile.FileName)));

            // A cut-off file is refused.
            Assert.Throws<DefinitionException>(() => ItemBlockCacheFile.Read(dump.AsSpan(12, 100).ToArray()));
        }

        /// <summary>
        /// The no-client-text rule for the item and goal files (docs/refactor-plan.md, "Static data": text ids only): no
        /// property named <c>name</c> or <c>description</c> at any depth, only the text ids.
        /// </summary>
        [Fact]
        public void NoItemOrGoalFile_HasANameOrDescriptionKey()
        {
            List<string> files = Directory.EnumerateFiles(Path.Combine(Committed, "items"), "*.json")
                .Concat(Directory.EnumerateFiles(Path.Combine(Committed, "achievements"), "*.json")).ToList();
            Assert.NotEmpty(files);
            var found = new List<string>();
            foreach (string file in files)
                Walk(JsonNode.Parse(File.ReadAllText(file)), Repo.RelativePath(file), found);
            Assert.True(found.Count == 0, string.Join("\n", found.Take(20)));

            static void Walk(JsonNode node, string where, List<string> found)
            {
                if (node is JsonObject obj)
                    foreach ((string key, JsonNode value) in obj)
                    {
                        if (key is "name" or "description")
                            found.Add($"{where}: key '{key}'");
                        Walk(value, where, found);
                    }
                else if (node is JsonArray array)
                    foreach (JsonNode item in array)
                        Walk(item, where, found);
            }
        }

        [Fact]
        public void EveryDefinitionFile_PointsAtItsKindsSchema()
        {
            foreach (string file in Directory.EnumerateFiles(Committed, "*.json", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file) == DefinitionManifest.FileName)
                    continue;
                JsonObject root = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
                string kind = root["kind"]!.GetValue<string>();
                string reference = root["$schema"]!.GetValue<string>();
                Assert.Equal(DefinitionSchemas.ReferenceFrom(Path.GetRelativePath(Committed, file).Replace('\\', '/'), kind), reference);
                Assert.True(File.Exists(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, reference))), $"{file}: {reference} does not exist");
            }
        }

        // ---- the schemas -----------------------------------------------------------------------------------------

        [Fact]
        public void TheSchemas_DescribeTheFilesAndTheConverterValues()
        {
            JsonObject items = DefinitionSchemas.Schema(DefinitionKinds.Default.Get(ItemsKind.Id));
            Assert.Equal("items", items["properties"]!["kind"]!["const"]!.GetValue<string>());
            Assert.Equal(1, items["properties"]!["schemaVersion"]!["const"]!.GetValue<int>());
            JsonNode entry = items["properties"]!["entries"]!["items"]!;
            Assert.Equal(new[] { "id", "flags0", "flags1" }, entry["properties"]!.AsObject().Select(p => p.Key).Take(3).ToArray());
            Assert.False(entry["properties"]!.AsObject().ContainsKey("name"));
            Assert.False(entry["additionalProperties"]!.GetValue<bool>());

            // u64 as a decimal string, f32 as a number, opaque bytes as {"$bytes": ...}.
            JsonObject props = DefinitionSchemas.Schema(DefinitionKinds.Default.Get(PropBaseKind.Id));
            Assert.Equal("string", props["properties"]!["envelope"]!["properties"]!["playerGuid"]!["type"]!.GetValue<string>());
            Assert.Equal("number", props["properties"]!["entries"]!["items"]!["properties"]!["unknown4C"]!["type"]!.GetValue<string>());
            JsonObject profiles = DefinitionSchemas.Schema(DefinitionKinds.Default.Get(ProfileDefinitionsKind.Id));
            Assert.Equal(new[] { "$bytes" }, profiles["properties"]!["entries"]!["items"]!["properties"]!["rawRecords"]!["required"]!.AsArray()
                .Select(n => n!.GetValue<string>()).ToArray());
            // A kind without an envelope allows only an empty one.
            Assert.Equal(0, items["properties"]!["envelope"]!["maxProperties"]!.GetValue<int>());
        }

        // ---- the checks find what they are for -------------------------------------------------------------------

        [Fact]
        public void Verify_FindsAnEditedFile_AStaleManifest_AndAStaleSchema()
        {
            using var scratch = new Scratch();
            string definitions = scratch.Sub("definitions"), schemas = scratch.Sub("schemas");
            Scratch.Save(definitions, CapturedDumps.Export(Dumps));
            foreach ((string name, byte[] bytes) in DefinitionSchemas.All())
                File.WriteAllBytes(Path.Combine(schemas, name), bytes);
            var source = new FileDefinitionSource(definitions);
            File.WriteAllBytes(Path.Combine(definitions, DefinitionManifest.FileName), DefinitionChecks.NextManifest(source, "2026-11-12.1", DateTime.UtcNow).Write());
            Assert.Empty(DefinitionChecks.Verify(source, Dumps, schemas));

            // One captured tint edited: the manifest's hash and the comparison with the dumps' export catch it (the
            // export itself still builds the dump).
            string tints = Path.Combine(definitions, "props", "prop-tints.json");
            DefinitionKindInfo tintKind = DefinitionKinds.Default.Get(PropTintsKind.Id);
            DefinitionFile file = DefinitionJson.ReadFile(File.ReadAllBytes(tints), tintKind, "props/prop-tints.json");
            ((PropTintValue)file.Entries[0]).SortOrder += 1;
            File.WriteAllBytes(tints, DefinitionJson.WriteFile(file, tintKind));
            List<string> problems = DefinitionChecks.Verify(source, Dumps, schemas);
            Assert.Equal(2, problems.Count);
            Assert.Contains(problems, p => p.StartsWith("prop-tints: hash", StringComparison.Ordinal));
            Assert.Contains(problems, p => p.StartsWith("props/prop-tints.json: differs", StringComparison.Ordinal));

            // The manifest written again takes the edit and the next counter; a schema file that no kind has is found.
            DefinitionManifest next = DefinitionChecks.NextManifest(source, null, new DateTime(2026, 11, 12));
            Assert.Equal("2026-11-12.2", next.BaselineVersion);
            File.WriteAllBytes(Path.Combine(definitions, DefinitionManifest.FileName), next.Write());
            Assert.Equal("2026-11-12.2", DefinitionChecks.NextManifest(source, null, new DateTime(2026, 11, 13)).BaselineVersion);   // nothing changed
            File.WriteAllText(Path.Combine(schemas, "gone.schema.json"), "{}\n");
            Assert.Equal(new[] { "schemas/gone.schema.json: no such kind is declared" }, DefinitionChecks.Schemas(DefinitionKinds.Default, schemas).ToArray());
        }

        [Fact]
        public void Verify_FindsAFileThatDoesNotLoad()
        {
            using var scratch = new Scratch();
            Scratch.Save(scratch.Root, CapturedDumps.Export(Dumps));
            string groups = Path.Combine(scratch.Root, "reference", "item-category-groups.json");
            // A bool written as a number: the strict reader refuses the entry, and the check names the file and entry.
            File.WriteAllText(groups, File.ReadAllText(groups).Replace("\"active\":true", "\"active\":2"));
            List<string> problems = DefinitionChecks.Codecs(new FileDefinitionSource(scratch.Root));
            Assert.Contains(problems, p => p.StartsWith("load: reference/item-category-groups.json: entry", StringComparison.Ordinal));
        }

        [Fact]
        public void Export_RefusesADumpWithAnotherHeader_OrOneThatIsMissing()
        {
            using var scratch = new Scratch();
            foreach (CapturedDump dump in CapturedDumps.Dumps)
                File.Copy(Path.Combine(Dumps, dump.FileName), Path.Combine(scratch.Root, dump.FileName));
            byte[] props = File.ReadAllBytes(Path.Combine(scratch.Root, CapturedDumps.PropBase.FileName));
            props[2] = 0x0B;   // the sub: VolumeListReply, not ListReply
            File.WriteAllBytes(Path.Combine(scratch.Root, CapturedDumps.PropBase.FileName), props);
            Assert.Contains("ED000A", Assert.Throws<DefinitionException>(() => CapturedDumps.Export(scratch.Root)).Message);

            File.Delete(Path.Combine(scratch.Root, CapturedDumps.Profiles.FileName));
            File.Copy(Path.Combine(Dumps, CapturedDumps.PropBase.FileName), Path.Combine(scratch.Root, CapturedDumps.PropBase.FileName), overwrite: true);
            Assert.Contains(CapturedDumps.Profiles.FileName, Assert.Throws<DefinitionException>(() => CapturedDumps.Export(scratch.Root)).Message);
        }

        [Fact]
        public void TheDumpHeaders_AreTheZoneCodecsOpcodes()
        {
            Assert.Equal("1E00", Convert.ToHexString(CapturedDumps.Items.Header));
            Assert.Equal("9200", Convert.ToHexString(CapturedDumps.Achievements.Header));
            Assert.Equal("ED00", Convert.ToHexString(CapturedDumps.PropBase.Header));
            Assert.Empty(CapturedDumps.PropTints.Header);
            Assert.Equal("2F000200", Convert.ToHexString(CapturedDumps.ItemCategories.Header));
            Assert.Equal("2F000300", Convert.ToHexString(CapturedDumps.Profiles.Header));
            Assert.Equal("2F000100", Convert.ToHexString(CapturedDumps.ItemClasses.Header));
        }
    }
}
