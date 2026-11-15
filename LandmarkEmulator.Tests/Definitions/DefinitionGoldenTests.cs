namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// Goldens of the definition data the server sends at login (docs/refactor-plan.md, step S0 of the static-data
    /// track): the bytes as the client receives them today, recorded from the unchanged code.
    ///
    /// <para><b>What they protect.</b> Step S5 of the rework replaced how this data is made: the item list and the goal
    /// list were a captured packet patched in place at start-up (the item builder, the goal builders) and are now made
    /// from the definition files (data/definitions); the reference-data and prop lists were read from a capture on every
    /// login and are now made once from the same files. The client must get the same bytes, in the same order, cut the
    /// same way, and a client that comes back from character select must still be told that its cached list is current
    /// (the relogin tag, which is a fingerprint of the list). Each test here records one of those outputs; the goldens
    /// were recorded from the code before the step.</para>
    ///
    /// <para><b>The data they need.</b> Only the definition files the server ships (data/definitions, copied next to
    /// the test assembly by the servers' project files; the store reads them there, as a server does beside its
    /// program), never the client's game files: no test of this project reads a client install or gameData folder, so
    /// the goldens record the server as it runs without them. Where a loader looks up a client text (the NPC quest goals
    /// search the goal list for an objective text) it takes its no-text path here; the golden pins that path.</para>
    ///
    /// <para><b>Re-recording.</b> Only on unchanged product code, in a tests-only commit:
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=DefinitionGolden tools/refactor/buildq.sh test</c> (see
    /// LandmarkEmulator.Tests/Golden/README.md). The loaders' tables are process-wide, so every test puts them back
    /// afterwards (<see cref="DefinitionsStaticState"/>) and leaves later tests the empty tables they expect.</para>
    /// </summary>
    public sealed class DefinitionGoldenTests
    {
        /// <summary>The player guid the per-player bodies (the tint palette) are sent to.</summary>
        private const ulong PlayerGuid = 0x7D00_0001;

        /// <summary>
        /// Runs <see cref="ItemDefinitionManager.Load"/> on the shipped item definitions (the live login list plus the
        /// items the server makes) as the start-up does, in a clean deterministic world with these settings, calls
        /// <paramref name="use"/>, and puts the manager's tables back.
        /// </summary>
        private static void WithItemDefinitions(Dictionary<string, string> settings, Action<FakeWorld> use, ulong zoneServerId = 1)
        {
            using var state = new DefinitionsStaticState(typeof(ItemDefinitionManager));
            using var world = new FakeWorld(c => c.ZoneServerId = zoneServerId, deterministic: true);
            using IDisposable config = DefinitionsStaticState.Settings(settings);
            // RelogTag is worked out once and kept: start without an earlier test's value.
            DefinitionsStaticState.Set(typeof(ItemDefinitionManager), "relogTag", null);
            ItemDefinitionManager.Load(Defs.Items, Defs.ItemBlocks);
            use(world);
        }

        /// <summary>
        /// The login list as one packet (setting ItemDefinitionChunkSize = 0, the live server's single packet): the
        /// CommandBase 0x4B body {u16 sub 0x4B, u32 size, u32 count, per item u16 compressed size, u16 size, LZ4
        /// block}, the captured 2,885 items followed by every item the server builds (figurines, Parlor unlockers,
        /// the Build Site Expansion, the Thank You Token, trial keys, fireworks, outfits, titles, Barren recipes).
        /// </summary>
        [Fact]
        public void ItemDefinitionGolden_LoginList_OnePacket()
        {
            WithItemDefinitions(new() { ["ItemDefinitionChunkSize"] = "0" }, world =>
            {
                List<(ZoneMessageOpcode Opcode, byte[] Body)> sent = SendLoginList(world);
                Assert.Equal(1, sent.Count);
                Assert.Equal(ZoneMessageOpcode.CommandBase, sent[0].Opcode);
                Golden.Match("Definitions/ItemDefinitions/LoginList", sent[0].Body,
                    "CommandBase 0x4B ItemDefinitions body at world entry, ItemDefinitionChunkSize 0 (one packet): the dump's items, then the server-built ones");
            });
        }

        /// <summary>
        /// The login list cut as the server sends it by default (ItemDefinitionChunkSize unset = 100 per packet): the
        /// same entries in the same order, each packet in the list's own layout. The bytes are the one-packet golden's
        /// (checked here: the packets' entries put together are exactly its entries), so this golden records the cut:
        /// per packet its header, the first and last item id and a SHA-256 of the whole body.
        /// </summary>
        [Fact]
        public void ItemDefinitionGolden_LoginList_DefaultChunks()
        {
            byte[] whole = null;
            WithItemDefinitions(new() { ["ItemDefinitionChunkSize"] = "0" }, world => whole = SendLoginList(world).Single().Body);
            WithItemDefinitions(new(), world =>
            {
                List<(ZoneMessageOpcode Opcode, byte[] Body)> sent = SendLoginList(world);
                Assert.True(sent.Count > 1, "the default setting cuts the list");
                var layout = new StringBuilder();
                var entries = new List<byte>();
                for (int i = 0; i < sent.Count; i++)
                {
                    Assert.Equal(ZoneMessageOpcode.CommandBase, sent[i].Opcode);
                    byte[] body = sent[i].Body;
                    ushort sub = BinaryPrimitives.ReadUInt16LittleEndian(body);
                    int size = BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(2));
                    int count = BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(6));
                    Assert.Equal(body.Length - 6, size);
                    List<uint> ids = ItemIds(body.AsSpan(10), count);
                    entries.AddRange(body.AsSpan(10).ToArray());
                    layout.Append($"packet {i}: sub 0x{sub:X2}, size {size}, count {count}, items {ids[0]}..{ids[^1]}, "
                        + $"{body.Length} bytes, sha256 {Convert.ToHexString(SHA256.HashData(body))}\n");
                }
                Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(whole.AsSpan(6)),
                    sent.Sum(p => BinaryPrimitives.ReadInt32LittleEndian(p.Body.AsSpan(6))));
                Assert.True(whole.AsSpan(10).SequenceEqual(entries.ToArray()), "the cut packets hold the one-packet list's entries, in order");
                Golden.MatchText("Definitions/ItemDefinitions/LoginList-DefaultChunks", layout.ToString(),
                    "the 0x4B login list as cut by default (ItemDefinitionChunkSize unset = 100 per packet): one line per packet");
            });
        }

        /// <summary>
        /// The relogin tag: the start of every relogin session key this server issues ("R", the zone server id's low 12
        /// bits as 3 hex digits, then 8 hex digits of an FNV-1a hash of the one-packet login list). A client back from
        /// character select whose key starts with it is not sent the list again, so the tag must stay the same while the
        /// list's bytes stay the same; it is recorded for two zone server ids (1, the default, and 93).
        /// </summary>
        [Fact]
        public void ItemDefinitionGolden_RelogTag()
        {
            var text = new StringBuilder();
            foreach (ulong zone in new ulong[] { 1, 93 })
                WithItemDefinitions(new(), _ => text.Append($"zone server {zone}: {ItemDefinitionManager.RelogTag}\n"), zone);
            Golden.MatchText("Definitions/ItemDefinitions/RelogTag", text.ToString(),
                "ItemDefinitionManager.RelogTag after Load, per zone server id");
        }

        /// <summary>
        /// What the server itself reads from each definition after Load (ItemDefinitionManager.Parse: ids, texts,
        /// slot, stack, models, tint, categories, abilities, prop, durability set, quality, flags, type, grant, input
        /// systems): one item per line, in the manager's table order. The record bytes themselves are in the
        /// LoginList golden (RawData is left out here). Inventory rules, tooltips, recipes and weapons read these
        /// fields, so a new loader must produce the same values.
        /// </summary>
        [Fact]
        public void ItemDefinitionGolden_ParsedDefinitions()
        {
            WithItemDefinitions(new(), _ =>
            {
                Dictionary<uint, ItemDefinitionManager.ItemDefinition> table = ItemDefinitionManager.DefinitionsForTests;
                Assert.True(table.Count > 2885, "the dump's items and the built ones");
                Golden.MatchText("Definitions/ItemDefinitions/ParsedDefinitions",
                    DefinitionsDump.Table(table, typeof(Dictionary<uint, ItemDefinitionManager.ItemDefinition>), null, "RawData"),
                    "ItemDefinitionManager's table after Load (RawData left out: the bytes are in LoginList.hex)");
            });
        }

        /// <summary>The login list the manager queues for a freshly started client (its ticket does not start with "R").</summary>
        private static List<(ZoneMessageOpcode Opcode, byte[] Body)> SendLoginList(FakeWorld world)
        {
            WorldSession session = world.Session(PlayerGuid, "Golden");
            FakeWorld.Outgoing(session);   // nothing else is queued, but start from an empty queue anyway
            ItemDefinitionManager.SendLoginList(session.Player);
            return FakeWorld.Outgoing(session);
        }

        /// <summary>The id (first u32 of the decompressed record) of each of <paramref name="count"/> list entries.</summary>
        private static List<uint> ItemIds(ReadOnlySpan<byte> entries, int count)
        {
            var ids = new List<uint>(count);
            int at = 0;
            for (int i = 0; i < count; i++)
            {
                ushort compressed = BinaryPrimitives.ReadUInt16LittleEndian(entries[at..]);
                ushort size = BinaryPrimitives.ReadUInt16LittleEndian(entries[(at + 2)..]);
                byte[] record = Lz4Block.Decode(entries.Slice(at + 4, compressed), size);
                ids.Add(BinaryPrimitives.ReadUInt32LittleEndian(record));
                at += 4 + compressed;
            }
            Assert.Equal(entries.Length, at);
            return ids;
        }

        // ------------------------------------------------------------------------------------------------ goals

        /// <summary>
        /// Runs <see cref="Achievements.Load"/> on the shipped goal definitions as the start-up does, calls
        /// <paramref name="use"/>, and puts the goal tables back. (The goldens were recorded with the item definitions
        /// loaded first, as at start-up: the goal builders took the tier and tutorial reward items' icons and name texts
        /// from them. Those entries are in the goal files now, so the loader no longer reads the item table.)
        /// </summary>
        private static void WithAchievements(Action use)
        {
            using var state = new DefinitionsStaticState(typeof(Achievements));
            using var world = new FakeWorld(deterministic: true);
            Achievements.Load(Defs.Achievements);
            use();
        }

        /// <summary>
        /// The goal template after <see cref="Achievements.Load"/>: the captured AchievementInitialize body (from its
        /// u8 sub 3: u32 count, the records) with every record the server adds appended (the 19 dailies made from
        /// record 669, the goal tiers, the advanced tutorial goals, the NPC quest goals). At zone-in each character gets
        /// a copy of these records with its own progress patched in at fixed offsets (the Records golden), so both the
        /// bytes and the offsets must survive the move to generated records.
        /// </summary>
        [Fact]
        public void AchievementGolden_Template()
        {
            WithAchievements(() =>
            {
                var template = (byte[])Private.Field(typeof(Achievements), "template");
                Assert.NotNull(template);
                Golden.Match("Definitions/Achievements/Template", template,
                    "Achievements.template after Load: AchievementBase sub 3 body (u8 sub, u32 count, records), server-made goals appended");
            });
        }

        /// <summary>
        /// The goal table Load builds from the template: per goal its ids, the offsets of its per-character fields
        /// (start / completion time, progress, objective state and count, reward recipients), rewards, meta-goal map,
        /// tier predecessor, daily flag and points, one goal per line in table order. These offsets are where
        /// SendInitial / SendAdd patch each character's progress in; the reward items are also listed (they keep goal
        /// rewards out of random drops).
        /// </summary>
        [Fact]
        public void AchievementGolden_Records()
        {
            WithAchievements(() =>
            {
                Dictionary<uint, Achievements.Achievement> table = Achievements.AchievementsForTests;
                Assert.True(table.Count > 898, "the capture's goals and the server-made ones");
                var rewardItems = ((HashSet<uint>)Private.Field(typeof(Achievements), "rewardItems")).OrderBy(i => i).ToList();
                Golden.MatchText("Definitions/Achievements/Records",
                    DefinitionsDump.Table(table, typeof(Dictionary<uint, Achievements.Achievement>))
                    + "reward items (sorted): " + string.Join(" ", rewardItems) + "\n",
                    "Achievements' goal table after Load (offsets into the Template golden), then the reward item set");
            });
        }

        /// <summary>
        /// The goldens above run the real loaders, whose tables are process-wide; afterwards the tables must be as
        /// they were (what <see cref="DefinitionsStaticState"/> is for), or every later test would see 2,900 items and
        /// 960 goals it did not define, and pass or fail depending on the order.
        /// </summary>
        [Fact]
        public void DefinitionGolden_LoadersLeaveNoTablesBehind()
        {
            int items = ItemDefinitionManager.Count, goals = Achievements.AchievementsForTests.Count;
            object template = Private.Field(typeof(Achievements), "template");
            object loginPacket = Private.Field(typeof(ItemDefinitionManager), "loginPacket");

            WithItemDefinitions(new(), _ => Assert.True(ItemDefinitionManager.Count > 2885));
            WithAchievements(() => Assert.True(Achievements.AchievementsForTests.Count > 898));

            Assert.Equal(items, ItemDefinitionManager.Count);
            Assert.Equal(goals, Achievements.AchievementsForTests.Count);
            Assert.Same(template, Private.Field(typeof(Achievements), "template"));
            Assert.Same(loginPacket, Private.Field(typeof(ItemDefinitionManager), "loginPacket"));
        }

        // ------------------------------------------------------------------------------------------------ reference data

        /// <summary>
        /// The prop definition list as the zone-in sends it (PropBase 0x0A, <see cref="Defs.PropBaseBody"/>, recorded
        /// from the capture the zone-in sent before step S5): u8 sub, the captured u64, bool, u32 count 1,982, the entries.
        /// </summary>
        [Fact]
        public void ReferenceDataGolden_PropBase()
            => Golden.Match("Definitions/ReferenceData/PropBase", Defs.PropBaseBody,
                "PropBase sub 0x0A prop definition list body as sent at zone-in");

        /// <summary>
        /// The item categories as the login sends them (ReferenceDataItemCategoryDefinitions,
        /// <see cref="Defs.ItemCategoriesBody"/>, WorldEntry's login step; recorded from the capture it sent before step
        /// S5): 158 categories.
        /// </summary>
        [Fact]
        public void ReferenceDataGolden_ItemCategories()
            => Golden.Match("Definitions/ReferenceData/ItemCategories", Defs.ItemCategoriesBody,
                "ReferenceDataItemCategoryDefinitions body as sent at login");

        /// <summary>
        /// The profile definitions as the login sends them (ReferenceDataProfileDefinitions,
        /// <see cref="Defs.ProfileDefinitionsBody"/>; recorded from the capture sent before step S5): 218 profiles, a
        /// layout the server does not decode yet.
        /// </summary>
        [Fact]
        public void ReferenceDataGolden_ProfileDefinitions()
            => Golden.Match("Definitions/ReferenceData/ProfileDefinitions", Defs.ProfileDefinitionsBody,
                "ReferenceDataProfileDefinitions body as sent at login");

        /// <summary>
        /// The prop tint palette as <see cref="Props.SendTintList"/> sends it to a player (PropBase 0x17
        /// AvailableTintsReply: the shipped capture with the receiving player's guid written over bytes 1-8; one group,
        /// 59 tints), sent at login and when the build tray's tint tab asks.
        /// </summary>
        [Fact]
        public void ReferenceDataGolden_PropTints()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession session = world.Session(PlayerGuid, "Golden");
            Props.SendTintList(session.Player);
            (ZoneMessageOpcode opcode, byte[] body) = FakeWorld.Outgoing(session).Single();
            Assert.Equal(ZoneMessageOpcode.PropBase, opcode);
            Golden.Match("Definitions/ReferenceData/PropTints", body,
                $"PropBase 0x17 AvailableTintsReply body as sent to player 0x{PlayerGuid:X}");
        }
    }
}
