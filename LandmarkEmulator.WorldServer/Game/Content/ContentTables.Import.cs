// ContentTables.Import.cs: a world's content/loot override files taken into its definition tables as the owner's
// patches, at the first start with Definitions:Source = Database (rewrite step S8; docs/refactor-plan.md, "Static
// data"). The import runs inside DefinitionStore.Load, after the seeder and before the tables are read.

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class ContentTables
    {
        /// <summary>The author of the imported patches.</summary>
        public const string ImportActor = "import:content";

        /// <summary>The folder the override folder becomes once its files were imported (beside it).</summary>
        public const string ImportedFolder = "content.imported";

        /// <summary>The import <see cref="DefinitionStore.Load(DefinitionsConfig, IDefinitionRepository, IDefinitionImport[])"/> runs.</summary>
        public static IDefinitionImport OverrideImport { get; } = new ContentOverrideImport();

        /// <summary>
        /// When the seeder has just seeded the loot kinds (the world's first start with the database source) and the
        /// override folder (<see cref="OverrideRoot"/>) holds content files, each file is read exactly as an override is read
        /// and written over its table's rows as patches (<see cref="DefinitionPatches"/>, author <see cref="ImportActor"/>;
        /// a file equal to the definitions makes none): creature-kills.json replaces the whole kill table (a creature kind
        /// the file lacks is removed, one it adds is added) and the kill extras; each other file patches its one entry.
        /// The folder is then renamed <see cref="ImportedFolder"/> (never deleted), so the tables, not the files, are the
        /// world's loot from then on and the effective tables are the ones the files gave.
        /// </summary>
        private sealed class ContentOverrideImport : IDefinitionImport
        {
            public string Import(IDefinitionRepository repository, DefinitionSeedReport report)
            {
                string[] lootKinds = [CreatureKillLoot.Kind, KillExtrasLoot.Kind, CavernResourcesLoot.Kind, ChestLoot.Kind, LostCrystalLoot.Kind];
                if (!report.Kinds.Any(k => k.Action == DefinitionSeedAction.Seeded && lootKinds.Contains(k.Kind)))
                    return null;
                string root = OverrideRoot();
                string folder = Path.Combine(root, "loot");
                List<string> files = LootFiles.Where(f => File.Exists(Path.Combine(folder, f))).ToList();
                if (files.Count == 0)
                    return null;
                DateTime at = GameClock.UtcNow;
                int rows = 0;
                foreach (string file in files)
                {
                    string text = File.ReadAllText(Path.Combine(folder, file));
                    switch (file)
                    {
                        case "creature-kills.json":
                            CreatureKillsFile kills = Parse<CreatureKillsFile>(text, file);
                            if (kills.Kinds == null)
                                throw new DefinitionException($"content/loot/{file}: no \"kinds\" (the world would not load it either); fix or move it before the first start.");
                            rows += DefinitionPatches.Import(repository, CreatureKillLoot.Kind,
                                kills.Kinds.Select(k => (k.Key, Document(new CreatureKillLoot
                                {
                                    Creature = k.Key,
                                    Loot = (k.Value ?? []).Select(r => new LootRoll { Item = r.Item, Min = r.Min, Max = r.Max }).ToList(),
                                }))).ToList(), wholeKind: true, ImportActor, at);
                            KillExtrasDto x = kills.KillExtras ?? new KillExtrasDto();
                            rows += One(repository, KillExtrasLoot.Kind, KillExtrasLoot.Entry, new KillExtrasLoot
                            {
                                CampfireItem = x.CampfireItem, CampfireChance = x.CampfireChance, LumenChance = x.LumenChance, LumenMin = x.LumenMin,
                                LumenMax = x.LumenMax, RecipeChance = x.RecipeChance, FungusRareChance = x.FungusRareChance,
                            }, at);
                            break;
                        case "cavern-resources.json":
                            CavernResourcesFile c = Parse<CavernResourcesFile>(text, file);
                            rows += One(repository, CavernResourcesLoot.Kind, CavernResourcesLoot.Entry, new CavernResourcesLoot
                            {
                                Uncommon = c.Uncommon, Rare = c.Rare, RareChance = c.RareChance, UncommonMin = c.UncommonMin, UncommonMax = c.UncommonMax,
                            }, at);
                            break;
                        case "cavern-treasure.json":
                        case "outpost-lost-chest.json":
                            ChestFile t = Parse<ChestFile>(text, file);
                            string id = file == "cavern-treasure.json" ? ChestLoot.CavernTreasure : ChestLoot.OutpostLostChest;
                            rows += One(repository, ChestLoot.Kind, id, new ChestLoot
                            {
                                Id = id, ResourcePool = t.ResourcePool, ResourceRolls = t.ResourceRolls, ShallowMin = t.ShallowMin, ShallowMax = t.ShallowMax,
                                DeepMin = t.DeepMin, DeepMax = t.DeepMax, ResourceMin = t.ResourceMin, ResourceMax = t.ResourceMax,
                                RecipeChance = t.RecipeChance, DynamiteChance = t.DynamiteChance, DynamiteItem = t.DynamiteItem,
                                Extras = t.Extras?.Select(e => new LootChanceRoll { Item = e.Item, Chance = e.Chance, Min = e.Min, Max = e.Max }).ToList(),
                            }, at);
                            break;
                        case "lost-crystal.json":
                            CrystalFile y = Parse<CrystalFile>(text, file);
                            rows += One(repository, LostCrystalLoot.Kind, LostCrystalLoot.Entry, new LostCrystalLoot
                            {
                                RecipeChance = y.RecipeChance, SecondRecipeChance = y.SecondRecipeChance, CampfireChance = y.CampfireChance,
                                CampfireItem = y.CampfireItem, AffinityEssences = y.AffinityEssences, AffinityMin = y.AffinityMin,
                                AffinityMax = y.AffinityMax, AdventureMin = y.AdventureMin, AdventureMax = y.AdventureMax, LumenMin = y.LumenMin,
                                LumenMax = y.LumenMax,
                            }, at);
                            break;
                    }
                }
                string target = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(root)) ?? root, ImportedFolder);
                for (int n = 2; Directory.Exists(target) || File.Exists(target); n++)
                    target = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(root)) ?? root, $"{ImportedFolder}-{n}");
                Directory.Move(root, target);
                string line = $"content overrides imported: {files.Count} file(s), {rows} row(s) patched; {root} moved to {target}";
                log.Info($"ContentTables: {line}.");
                return line;
            }

            /// <summary>An override file read as <see cref="ReadMergedJson{T}"/> reads it.</summary>
            private static T Parse<T>(string text, string file)
            {
                try
                {
                    return JsonSerializer.Deserialize<T>(text, jsonOptions) ?? throw new InvalidDataException("empty JSON");
                }
                catch (Exception e) when (e is JsonException or InvalidDataException or NotSupportedException)
                {
                    throw new DefinitionException($"content/loot/{file} does not read ({e.Message}); fix or move it before the first start "
                        + "with Definitions:Source = Database.", e);
                }
            }

            private static int One<TEntry>(IDefinitionRepository repository, string kind, string key, TEntry entry, DateTime at)
                => DefinitionPatches.Import(repository, kind, [(key, Document(entry))], wholeKind: false, ImportActor, at);

            private static System.Text.Json.Nodes.JsonObject Document<TEntry>(TEntry entry)
            {
                DefinitionKindInfo kind = DefinitionKinds.Default.Get(typeof(TEntry));
                return JsonSerializer.SerializeToNode(entry, kind.EntryType, kind.JsonOptions).AsObject();
            }
        }
    }
}
