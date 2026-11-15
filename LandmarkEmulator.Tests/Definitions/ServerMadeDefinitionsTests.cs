// ServerMadeDefinitionsTests.cs: the item definitions and goals the server makes itself, as definition files
// (data/definitions/items/*.json, achievements/*.json; rewrite steps S4 and S5, docs/refactor-plan.md "Static data"),
// and the proof that the login list, its cut, its relogin tag and the goal template built from them are the S0 goldens.

namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// <para><b>What the files are.</b> Besides the captured lists, the login list holds items the server makes itself
    /// (figurines, Parlor unlockers, the Build Site Expansion, the Thank You Token, trial keys, fireworks, outfits,
    /// titles, Barren recipes), and the goal template holds goals it makes (dailies, goal tiers, the advanced tutorial
    /// goals, the NPC quest goals). Until step S5 the server made them at start-up by patching captured template records,
    /// and these files were that output (step S4 wrote them from the builders, S5's preparation in the start-up's load
    /// order). Since S5 they are the data: the builders are gone and the server reads the files.</para>
    ///
    /// <para><b>The checks.</b> The files hold exactly the ids the server's code hands out, in the manifest's order. From
    /// the committed files alone (no dump): the 0x4B login list in one packet, its default cut at 100 per packet, the
    /// relogin tag the server computes from it (zone server ids 1 and 93) and the goal template are byte for byte / line
    /// for line the S0 goldens (read, never re-recorded here).</para>
    /// </summary>
    public sealed class ServerMadeDefinitionsTests
    {
        /// <summary>Items in the live dump (the captured file).</summary>
        private const int CapturedItems = 2885;

        /// <summary>Goals in the live dump.</summary>
        private const int CapturedGoals = 898;

        private static string Committed => Repo.PathOf("data", "definitions");

        /// <summary>The wire order of the kinds spread over several files: the captured file, then the server-made ones.</summary>
        internal static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> FileOrder = new Dictionary<string, IReadOnlyList<string>>
        {
            [ItemsKind.Id] = new[] { ItemsKind.CapturedFile, "items/server.json", "items/fireworks.json", "items/cosmetics.json", "items/barren-recipes.json" },
            [AchievementsKind.Id] = new[] { AchievementsKind.CapturedFile, "achievements/dailies.json", "achievements/tiers.json",
                "achievements/tutorial.json", "achievements/npc-quests.json" },
        };

        /// <summary>The entry keys of each file of a kind, in the manifest's order.</summary>
        private static Dictionary<string, List<string>> KeysByFile<T>() where T : class
        {
            var source = new FileDefinitionSource(Committed);
            DefinitionKindInfo kind = source.Kinds.Get<T>();
            return source.ReadFiles(kind).ToDictionary(f => f.Path, f => f.Entries.Select(e => kind.KeyOf(e)).ToList());
        }

        [Fact]
        public void TheManifest_ListsTheServerMadeFiles_AfterTheCapturedOnes()
        {
            DefinitionManifest manifest = new FileDefinitionSource(Committed).ReadManifest();
            Assert.Equal(FileOrder[ItemsKind.Id], manifest.Kinds[ItemsKind.Id].Files);
            Assert.Equal(FileOrder[AchievementsKind.Id], manifest.Kinds[AchievementsKind.Id].Files);
            Assert.Empty(new FileDefinitionSource(Committed).Verify());
        }

        /// <summary>
        /// The server-made item files hold the ids the code hands out or names, each file in its code's order: the
        /// figurines, the Parlor unlockers, the Build Site Expansion, the Thank You Token and the trial keys
        /// (ServerItemIds, Unlockers), the fireworks (Fireworks.Kinds), the outfits then the titles (Cosmetics), the
        /// Barren recipes (BarrenRecipes.All).
        /// </summary>
        [Fact]
        public void TheServerMadeItemFiles_HoldTheIdsTheCodeUses_InOrder()
        {
            Dictionary<string, List<string>> files = KeysByFile<ItemDefinitionRecord>();
            static List<string> Keys(IEnumerable<uint> ids) => ids.Select(i => i.ToString(CultureInfo.InvariantCulture)).ToList();
            Assert.Equal(CapturedItems, files[ItemsKind.CapturedFile].Count);
            Assert.Equal(Keys(new[]
            {
                ServerItemIds.ShadowWolfFigurine, ServerItemIds.StagFigurine, ServerItemIds.CockatriceFigurine, ServerItemIds.BunnyFigurine,
                ServerItemIds.BeetleFigurine, ServerItemIds.JackalopeFigurine, ServerItemIds.LopEarBunnyFigurine,
                Unlockers.FantasyParlorPack, Unlockers.CowboyHat, Unlockers.NinjaMask, Unlockers.SamuraiHelmet,
                ServerItemIds.BuildSiteExpansion, ServerItemIds.ThankYouToken, ServerItemIds.TrialKey, ServerItemIds.TrialKeyMailed,
            }), files["items/server.json"]);
            Assert.Equal(Keys(Fireworks.Kinds.Select(k => k.ItemId)), files["items/fireworks.json"]);
            Assert.Equal(Keys(LandmarkEmulator.Shared.Game.Cosmetics.Outfits.Select(o => o.Id)
                .Concat(LandmarkEmulator.Shared.Game.Cosmetics.Titles.Select(t => t.Id))), files["items/cosmetics.json"]);
            Assert.Equal(Keys(BarrenRecipes.All.Select(r => r.ItemId)), files["items/barren-recipes.json"]);
        }

        /// <summary>
        /// The server-made goal files: the dailies the capture lacks (DailyGoals.All without the captured 669 and 679),
        /// tiers the code links to the tier that unlocks them, the three tutorial goals and the two NPC quest goals.
        /// </summary>
        [Fact]
        public void TheServerMadeGoalFiles_HoldTheIdsTheCodeUses_InOrder()
        {
            Dictionary<string, List<string>> files = KeysByFile<AchievementRecord>();
            static List<string> Keys(IEnumerable<uint> ids) => ids.Select(i => i.ToString(CultureInfo.InvariantCulture)).ToList();
            Assert.Equal(CapturedGoals, files[AchievementsKind.CapturedFile].Count);
            Assert.Equal(Keys(DailyGoals.All.Where(d => d.Id is not (669 or 679)).Select(d => d.Id)), files["achievements/dailies.json"]);
            Assert.Equal(38, files["achievements/tiers.json"].Count);
            Assert.Equal(Keys(new[] { Achievements.GettingCrafty, Achievements.BuildingBlockBasics, Achievements.ModularThinking }),
                files["achievements/tutorial.json"]);
            Assert.Equal(Keys(new[] { Achievements.ScoutsErrand, Achievements.HerbalistsGift }), files["achievements/npc-quests.json"]);

            using var state = new DefinitionsStaticState(typeof(Achievements));
            using var world = new FakeWorld(deterministic: true);
            Achievements.Load(new FileDefinitionSource(Committed).Load<AchievementRecord>());
            Assert.All(files["achievements/tiers.json"], id => Assert.NotEqual(0u, Achievements.Get(uint.Parse(id, CultureInfo.InvariantCulture)).UnlockedBy));
        }

        // ---- the proof: JSON -> the S0 goldens -------------------------------------------------------------------

        private static (DefinitionSet<ItemDefinitionRecord> Items, ItemDefinitionBlockCache Cache) CommittedItems()
            => (new FileDefinitionSource(Committed).Load<ItemDefinitionRecord>(), ItemBlockCacheFile.ReadFrom(Committed));

        /// <summary>A .hex golden's bytes (read only).</summary>
        private static byte[] HexGolden(params string[] path)
        {
            string file = Path.Combine(Golden.Folder, Path.Combine(path));
            return Golden.ParseBlocks(File.ReadAllText(file), file, packets: false)[0];
        }

        /// <summary>A .txt golden's lines without its comment lines (read only).</summary>
        private static string[] TextGolden(params string[] path)
            => File.ReadAllText(Path.Combine(Golden.Folder, Path.Combine(path))).Replace("\r\n", "\n").Split('\n')
                .Where(l => l.Length > 0 && !l.StartsWith("# ", StringComparison.Ordinal)).ToArray();

        [Fact]
        public void TheLoginList_BuiltFromTheJson_IsTheGolden_InOnePacket()
        {
            (DefinitionSet<ItemDefinitionRecord> items, ItemDefinitionBlockCache cache) = CommittedItems();
            byte[] golden = HexGolden("Definitions", "ItemDefinitions", "LoginList.hex");
            byte[] built = DefinitionPackets.ItemDefinitions(items, cache);
            Assert.True(golden.AsSpan().SequenceEqual(built), Golden.DescribeDifference(golden, built));
        }

        /// <summary>
        /// The default cut (ItemDefinitionChunkSize unset = 100 per packet): each packet is the list's own layout over
        /// its 100 entries, so the JSON's records cut the same way give the golden's lines (header, first and last id,
        /// SHA-256 of the body). The 0 setting is the one packet above.
        /// </summary>
        [Fact]
        public void TheLoginList_BuiltFromTheJson_CutAt100_IsTheDefaultChunksGolden()
        {
            (DefinitionSet<ItemDefinitionRecord> items, ItemDefinitionBlockCache cache) = CommittedItems();
            var lines = new List<string>();
            for (int first = 0, i = 0; first < items.Count; first += 100, i++)
            {
                List<ItemDefinitionRecord> slice = items.InOrder.Skip(first).Take(100).ToList();
                byte[] body = DefinitionPackets.ItemDefinitions(slice, cache);
                ushort sub = BinaryPrimitives.ReadUInt16LittleEndian(body);
                int size = BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(2));
                int count = BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(6));
                lines.Add($"packet {i}: sub 0x{sub:X2}, size {size}, count {count}, items {slice[0].Id}..{slice[^1].Id}, "
                    + $"{body.Length} bytes, sha256 {Convert.ToHexString(SHA256.HashData(body))}");
            }
            Assert.Equal(TextGolden("Definitions", "ItemDefinitions", "LoginList-DefaultChunks.txt"), lines.ToArray());
        }

        /// <summary>
        /// The relogin tag the server computes (ItemDefinitionManager.RelogTag: the zone server id and an FNV-1a hash of
        /// the one-packet login list), given the list built from the JSON as its login packet: the golden's tags.
        /// </summary>
        [Fact]
        public void TheRelogTag_OfTheLoginListBuiltFromTheJson_IsTheGolden()
        {
            (DefinitionSet<ItemDefinitionRecord> items, ItemDefinitionBlockCache cache) = CommittedItems();
            byte[] built = DefinitionPackets.ItemDefinitions(items, cache);
            var lines = new List<string>();
            foreach (ulong zone in new ulong[] { 1, 93 })
            {
                using var state = new DefinitionsStaticState(typeof(ItemDefinitionManager));
                using var world = new FakeWorld(c => c.ZoneServerId = zone, deterministic: true);
                DefinitionsStaticState.Set(typeof(ItemDefinitionManager), "loginPacket", built);
                DefinitionsStaticState.Set(typeof(ItemDefinitionManager), "relogTag", null);
                lines.Add($"zone server {zone}: {ItemDefinitionManager.RelogTag}");
            }
            Assert.Equal(TextGolden("Definitions", "ItemDefinitions", "RelogTag.txt"), lines.ToArray());
        }

        [Fact]
        public void TheGoalTemplate_BuiltFromTheJson_IsTheGolden()
        {
            DefinitionSet<AchievementRecord> goals = new FileDefinitionSource(Committed).Load<AchievementRecord>();
            byte[] golden = HexGolden("Definitions", "Achievements", "Template.hex");
            byte[] built = DefinitionPackets.AchievementInitialize(goals);
            Assert.True(golden.AsSpan().SequenceEqual(built), Golden.DescribeDifference(golden, built));
        }

        /// <summary>
        /// The server-made items go out as literal-only blocks (as the builder made them; the captured blocks are only for
        /// the captured records), and the captured ones as their captured blocks.
        /// </summary>
        [Fact]
        public void TheServerMadeItems_AreLiteralBlocks_TheCapturedOnesTheirCapturedBlocks()
        {
            (DefinitionSet<ItemDefinitionRecord> items, ItemDefinitionBlockCache cache) = CommittedItems();
            Assert.True(items.Count > CapturedItems);
            Assert.All(items.InOrder.Take(CapturedItems), r => Assert.True(cache.TryGet(r.ToBytes(), out _)));
            Assert.All(items.InOrder.Skip(CapturedItems), r => Assert.Equal(Lz4Block.EncodeLiterals(r.ToBytes()),
                ItemDefinitionBlockCache.BlockFor(r.ToBytes(), cache)));
        }
    }
}
