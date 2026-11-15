// LootDefinitionsTests.cs: the loot tables as definitions (rewrite step S8; docs/refactor-plan.md, "Static data"):
// ContentTables loads from data/definitions/loot exactly the tables it loaded from the content files the world shipped
// before (kept as test data in ContentLoot/), and the content files it seeds read back as the same tables.

namespace LandmarkEmulator.Tests.Definitions.Seeding
{
    public sealed class LootDefinitionsTests : IDisposable
    {
        private readonly string scratch = Path.Combine(Path.GetTempPath(), "loot-definitions-" + Guid.NewGuid().ToString("N"));
        private readonly string prevBaked = ContentTables.BakedRootOverride, prevOverride = ContentTables.OverrideRootOverride;
        private readonly object prevTables = ContentTables.CurrentForTests;

        /// <summary>The content files the world shipped before step S8 (Resources/Content/loot), as test data.</summary>
        private static string ShippedContentFiles => Repo.PathOf("LandmarkEmulator.Tests", "Definitions", "Seeding", "ContentLoot");

        public void Dispose()
        {
            ContentTables.BakedRootOverride = prevBaked;
            ContentTables.OverrideRootOverride = prevOverride;
            ContentTables.CurrentForTests = prevTables;
            try { Directory.Delete(scratch, true); } catch { /* temp */ }
        }

        private string Folder(string name)
        {
            string folder = Path.Combine(scratch, name);
            Directory.CreateDirectory(Path.Combine(folder, "loot"));
            return folder;
        }

        /// <summary>Every table ContentTables serves, as one JSON text (each creature key of <paramref name="keys"/>).</summary>
        private static string Tables(IEnumerable<string> keys)
        {
            var text = new StringBuilder();
            foreach (string key in keys.Order(StringComparer.Ordinal))
                text.Append(key).Append(": ").AppendLine(JsonSerializer.Serialize(ContentTables.KillLoot(key)));
            text.AppendLine("killExtras: " + JsonSerializer.Serialize(ContentTables.KillExtrasTable()));
            text.AppendLine("cavern: " + JsonSerializer.Serialize(ContentTables.CavernResourcesTable()));
            text.AppendLine("caveTreasure: " + JsonSerializer.Serialize(ContentTables.CaveTreasureTable()));
            text.AppendLine("lostChest: " + JsonSerializer.Serialize(ContentTables.LostChestTable()));
            text.AppendLine("crystal: " + JsonSerializer.Serialize(ContentTables.CrystalLootTable()));
            return text.ToString();
        }

        private static List<string> ShippedCreatureKeys()
        {
            using JsonDocument kills = JsonDocument.Parse(File.ReadAllText(Path.Combine(ShippedContentFiles, "creature-kills.json")));
            return kills.RootElement.GetProperty("kinds").EnumerateObject().Select(p => p.Name).ToList();
        }

        /// <summary>
        /// The tables from the definitions equal the tables from the content files the world shipped before: every
        /// creature kind's lines, the kill extras, the cavern resources, both chest tables and the Lost Crystal loot.
        /// </summary>
        [Fact]
        public void TheLootDefinitions_GiveTheTablesTheShippedContentFilesGave()
        {
            List<string> keys = ShippedCreatureKeys();
            Assert.Equal(string.Join(",", keys), string.Join(",", Defs.LootCreatureKills.Keys), "the creature kinds, in the file's order");

            string old = Folder("old");
            foreach (string file in Directory.EnumerateFiles(ShippedContentFiles, "*.json"))
                File.Copy(file, Path.Combine(old, "loot", Path.GetFileName(file)));
            ContentTables.BakedRootOverride = old;
            ContentTables.OverrideRootOverride = Folder("no-overrides-1");
            Assert.Null(ContentTables.Reload());
            string fromContentFiles = Tables(keys);

            ContentTables.BakedRootOverride = null;
            ContentTables.OverrideRootOverride = Folder("no-overrides-2");
            Assert.Null(ContentTables.Reload());
            Assert.Contains("definitions", ContentTables.BakedRoot());
            Assert.Equal(fromContentFiles, Tables(keys));
            Assert.True(fromContentFiles.Length > 1000, fromContentFiles);
        }

        /// <summary>
        /// The first start writes the five tables as content files (camelCase, a <c>_meta</c> remark first) into the empty
        /// override folder, leaves a file the owner already has alone, and the written files read back as the same tables.
        /// </summary>
        [Fact]
        public void TheSeededContentFiles_ReadBackAsTheSameTables()
        {
            List<string> keys = ShippedCreatureKeys();
            ContentTables.BakedRootOverride = null;
            ContentTables.OverrideRootOverride = Folder("empty");
            Assert.Null(ContentTables.Reload());
            string fromDefinitions = Tables(keys);

            string host = Folder("host");
            File.WriteAllText(Path.Combine(host, "loot", "lost-crystal.json"), "{ \"recipeChance\": 0.9 }");
            ContentTables.OverrideRootOverride = host;
            ContentTables.Init();
            Assert.Equal(string.Join(",", ContentTables.LootFiles), string.Join(",", Directory.EnumerateFiles(Path.Combine(host, "loot"))
                .Select(Path.GetFileName).Order(StringComparer.Ordinal)));
            Assert.Equal("{ \"recipeChance\": 0.9 }", File.ReadAllText(Path.Combine(host, "loot", "lost-crystal.json")), "an owner's file is kept");
            Assert.Equal(0.9, ContentTables.CrystalLootTable().RecipeChance, 5);
            string kills = File.ReadAllText(Path.Combine(host, "loot", "creature-kills.json"));
            Assert.True(kills.TrimStart().StartsWith("{") && kills.IndexOf("\"_meta\"", StringComparison.Ordinal) < kills.IndexOf("\"kinds\"", StringComparison.Ordinal), kills[..200]);
            Assert.Contains("\"campfireChance\": 0.05", kills);

            File.Delete(Path.Combine(host, "loot", "lost-crystal.json"));
            ContentTables.Init();
            Assert.Equal(fromDefinitions, Tables(keys), "the seeded files are the definitions' tables");
        }

        /// <summary>
        /// The import of step S8: at the first start with the database source, each content override file that differs
        /// from the definitions becomes the owner's patches (author import:content): the kill table whole (a kind the file
        /// dropped is removed, one it added is added), the kill extras, a chest table; an unchanged file makes none. The
        /// folder is renamed content.imported, and the tables the world then loads from the database are exactly the ones
        /// the override files gave.
        /// </summary>
        [Fact]
        public void TheOverrideFiles_BecomePatches_WithTheSameEffectiveTables()
        {
            string root = Path.Combine(Folder("world"), "content");
            string loot = Path.Combine(root, "loot");
            Directory.CreateDirectory(loot);
            var kills = System.Text.Json.Nodes.JsonNode.Parse(ContentTables.ContentFile("creature-kills.json"))!.AsObject();
            var kinds = kills["kinds"]!.AsObject();
            string dropped = kinds.First().Key;
            kinds.Remove(dropped);
            kinds["test_kind"] = System.Text.Json.Nodes.JsonNode.Parse("[{\"item\":36,\"min\":1,\"max\":2}]");
            kills["killExtras"]!["campfireChance"] = 0.42;
            File.WriteAllText(Path.Combine(loot, "creature-kills.json"), kills.ToJsonString());
            var treasure = System.Text.Json.Nodes.JsonNode.Parse(ContentTables.ContentFile("cavern-treasure.json"))!.AsObject();
            treasure["shallowMin"] = 7;
            File.WriteAllText(Path.Combine(loot, "cavern-treasure.json"), treasure.ToJsonString());
            File.WriteAllText(Path.Combine(loot, "lost-crystal.json"), ContentTables.ContentFile("lost-crystal.json"));
            List<string> keys = kinds.Select(k => k.Key).ToList();

            ContentTables.BakedRootOverride = null;
            ContentTables.OverrideRootOverride = root;
            Assert.Null(ContentTables.Reload());
            string fromFiles = Tables(keys);
            Assert.Contains("\"CampfireChance\":0.42", fromFiles);

            var repository = new InMemoryDefinitionRepository();
            try
            {
                IDefinitionSource source = DefinitionStore.SourceOf(new DefinitionsConfig { Source = DefinitionSourceKind.Database },
                    out ItemDefinitionBlockCache blocks, repository, ContentTables.OverrideImport);
                Assert.Contains("content overrides imported: 3 file(s)", source.Description);
                Assert.False(Directory.Exists(root), "the override folder was moved");
                Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(root)!, ContentTables.ImportedFolder, "loot", "creature-kills.json")));

                LandmarkEmulator.Database.World.Model.DefinitionModel Row(string kind, string key) => repository.Row(kind, key);
                Assert.Equal("removed", Row(CreatureKillLoot.Kind, dropped).State);
                Assert.Equal("added", Row(CreatureKillLoot.Kind, "test_kind").State);
                Assert.Equal("{\"campfireChance\":0.42}", Row(KillExtrasLoot.Kind, KillExtrasLoot.Entry).Patch);
                Assert.Equal("{\"shallowMin\":7}", Row(ChestLoot.Kind, ChestLoot.CavernTreasure).Patch);
                Assert.Equal(ContentTables.ImportActor, Row(ChestLoot.Kind, ChestLoot.CavernTreasure).UpdatedBy);
                Assert.Equal("baseline", Row(LostCrystalLoot.Kind, LostCrystalLoot.Entry).State, "an unchanged file makes no patch");
                Assert.Null(Row(LostCrystalLoot.Kind, LostCrystalLoot.Entry).Patch);

                DefinitionStore.Use(source, blocks);
                Assert.True(DefinitionStore.ReadsDatabase);
                Assert.Null(ContentTables.Reload());
                Assert.Equal(fromFiles, Tables(keys), "the database's effective tables are the override files' tables");

                // A later start: nothing seeded now, so nothing is imported again.
                Assert.False(DefinitionStore.SourceOf(new DefinitionsConfig { Source = DefinitionSourceKind.Database },
                    out _, repository, ContentTables.OverrideImport).Description.Contains("imported"), "imported twice");
            }
            finally
            {
                DefinitionStore.Open(new DefinitionsConfig());
            }
        }
    }
}
