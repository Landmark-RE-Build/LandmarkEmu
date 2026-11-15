namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// The goal tracker behind the crafting window's Watch button and the Journal's watch (user report 2026-10-18, "the
    /// Watch button in the craft menus does not seem to work"; Achievements.WatchableGoal has the client trace):
    /// TrackerUpdate (0x92 sub 0x0C, reader FUN_142e28e60) tracks / untracks, the set comes back in TrackerInitialize
    /// (sub 0x0B), a completed goal leaves it (client FUN_142e2e390), and a recipe names only a goal that exists.
    /// </summary>
    public class AchievementTrackerRuleTests : IDisposable
    {
        // Ids far from the capture's (≤ ~2300) so nothing else in the process knows them.
        private const uint Goal = 990_728, OtherGoal = 990_720, NoSuchGoal = 990_306;
        private const ulong Player = 0x7700_0000_0000_0001;

        private readonly FakeWorld world = new();
        private readonly Dictionary<uint, Achievements.Achievement> achievements = Achievements.AchievementsForTests;

        public AchievementTrackerRuleTests()
        {
            achievements[Goal] = new Achievements.Achievement { Id = Goal };
            achievements[OtherGoal] = new Achievements.Achievement { Id = OtherGoal };
        }

        public void Dispose()
        {
            achievements.Remove(Goal);
            achievements.Remove(OtherGoal);
            // The lazily built text index may have been built from the test goals: let the next user rebuild it.
            Achievements.ObjectivesByTextForTests = null;
            world.Dispose();
        }

        /// <summary>The client's TrackerUpdate body after the sub byte: u32 0 (no records), u32 n, n × u32, u32 removed [P].</summary>
        private static byte[] TrackerUpdate(bool removed, params uint[] ids)
        {
            var bytes = new MemoryStream();
            void U32(uint v) => bytes.Write(BitConverter.GetBytes(v));
            bytes.WriteByte((byte)AchievementSub.TrackerUpdate);
            U32(0);
            U32((uint)ids.Length);
            foreach (uint id in ids)
                U32(id);
            U32(removed ? 1u : 0u);
            return ZoneWire.Of(ZoneMessageOpcode.AchievementBase, bytes.ToArray());
        }

        private WorldSession NewSession(ulong guid)
        {
            WorldSession session = world.Session(guid, "Watcher");
            Unlocks.Clear(session.Player, Unlocks.TrackedAchievement);
            return session;
        }

        /// <summary>The kept set, sorted, as "id,id".</summary>
        private static string Tracked(WorldSession session)
            => string.Join(",", Unlocks.Values(session.Player.PlayerGuid, Unlocks.TrackedAchievement).OrderBy(x => x));

        private static string Ids(params uint[] ids) => string.Join(",", ids.OrderBy(x => x));

        [Fact]
        public void Watch_TracksTheGoal_AndWatchAgainUntracksIt()
        {
            WorldSession session = NewSession(Player);
            FakeWorld.Feed(session, TrackerUpdate(false, Goal));
            Assert.Equal(Ids(Goal), Tracked(session));

            FakeWorld.Feed(session, TrackerUpdate(false, OtherGoal));
            Assert.Equal(Ids(Goal, OtherGoal), Tracked(session));

            FakeWorld.Feed(session, TrackerUpdate(true, Goal));
            Assert.Equal(Ids(OtherGoal), Tracked(session));
        }

        /// <summary>The kept set is what TrackerInitialize (sent at zone-in) carries: sub 0x0B, u32 n, n × u32.</summary>
        [Fact]
        public void TrackedGoals_AreSentBackInTrackerInitialize()
        {
            WorldSession session = NewSession(Player + 1);
            FakeWorld.Feed(session, TrackerUpdate(false, Goal));
            FakeWorld.Outgoing(session);

            Private.Call(typeof(Achievements), "SendTracker", session);
            var (opcode, body) = Assert.Single(FakeWorld.Outgoing(session));
            Assert.Equal(ZoneMessageOpcode.AchievementBase, opcode);
            var reader = new GamePacketReader(body);
            Assert.Equal((byte)AchievementSub.TrackerInitialize, reader.ReadByte());
            Assert.Equal(1u, reader.ReadUInt());
            Assert.Equal(Goal, reader.ReadUInt());
            Assert.Equal(0u, reader.BytesRemaining);
        }

        /// <summary>A goal the client can't hold (no record) is not kept: nothing could show it.</summary>
        [Fact]
        public void UnknownGoal_IsNotKept()
        {
            WorldSession session = NewSession(Player + 2);
            FakeWorld.Feed(session, TrackerUpdate(false, NoSuchGoal, Goal));
            Assert.Equal(Ids(Goal), Tracked(session));
        }

        /// <summary>The client drops a completed goal from its tracked set (FUN_142e2e390); the server's copy follows.</summary>
        [Fact]
        public void CompletedGoal_LeavesTheTrackedSet()
        {
            WorldSession session = NewSession(Player + 3);
            FakeWorld.Feed(session, TrackerUpdate(false, Goal, OtherGoal));

            Private.Call(typeof(Achievements), "Complete", session, achievements[Goal], new List<CharacterObjectiveModel>());

            Assert.Equal(Ids(OtherGoal), Tracked(session));
            Assert.True(FakeWorld.Outgoing(session).Any(p => p.Opcode == ZoneMessageOpcode.AchievementBase
                && p.Body.Length == 5 && p.Body[0] == AchievementSub.Complete && BitConverter.ToUInt32(p.Body, 1) == Goal), "AchievementComplete sent");
        }

        /// <summary>
        /// Recipe record +0x40 (the Watch button's AchievementId): the tracker id when its goal exists, else 0 so the
        /// button is disabled (177 station recipes' tracker ids have no goal record).
        /// </summary>
        [Fact]
        public void RecipeRecord_NamesOnlyAnExistingGoal()
        {
            Assert.Equal(Goal, Achievements.WatchableGoal(Goal));
            Assert.Equal(0u, Achievements.WatchableGoal(NoSuchGoal));
            Assert.Equal(0u, Achievements.WatchableGoal(0));
        }

        /// <summary>
        /// S10 (docs/refactor-plan.md, "Static data"): the PropDefs name the creature-faction and placed-prop goals read
        /// (Achievements.AllNamesOf, NAME_STRING_ID by prop id) is the same through the shared GameTables.PropDefs as
        /// through the old GameTable reader, on the synthetic fixture Data/ClientTables/L4/PropDefs.txt: a prop with a
        /// name, one with none, a repeated id (the first row is kept) and an id that is not in the table.
        /// </summary>
        [Fact]
        public void PropNames_ReadThroughGameTables_AreTheOldReadersNames()
        {
            string folder = ClientTableFixtures.Folder("L4");
            var old = new GameTable<PropDefEntry>(Path.Combine(folder, "PropDefs.txt"), true);
            try
            {
                GameTables.UseForTests(KeyedClientTable<PropDefsRow>.Load(folder));
                uint[] ids = { 990_100, 990_101, 990_102, 990_199 };
                Assert.Equal(ids.Select(id => old.GetEntry(id)?.NameStringId ?? 0),
                    ids.Select(id => GameTables.PropDefs.GetEntry(id)?.NameStringId ?? 0));
                Assert.Equal(new uint[] { 700_100, 0, 700_102, 0 }, ids.Select(id => GameTables.PropDefs.GetEntry(id)?.NameStringId ?? 0));
            }
            finally
            {
                GameTables.ResetForTests();
            }
        }

        /// <summary>
        /// S10 (docs/refactor-plan.md, "Static data"): the recipe tracker goals by crafted item
        /// (Achievements.TrackerGoalsByItem) are built from the shared GameTables.Recipes and equal the same rule over
        /// the old GameTable reader, on the synthetic fixture Data/ClientTables/L4/Recipes.txt: two recipes of one item,
        /// one with a tracker id and one without; two recipes of another item with the same tracker id (kept once); a
        /// tracker id with no goal record (no entry); a repeated recipe id (the first row is kept, so its item has none).
        /// </summary>
        [Fact]
        public void TrackerGoalsByItem_ReadsGameTablesRecipes_LikeTheOldReader()
        {
            string folder = ClientTableFixtures.Folder("L4");
            var old = new GameTable<RecipeEntry>(Path.Combine(folder, "Recipes.txt"), true);
            Dictionary<uint, uint[]> expected = old.Entries
                .Where(r => r.TrackerAchievementId != 0 && achievements.ContainsKey(r.TrackerAchievementId))
                .GroupBy(r => r.ItemDefinitionId)
                .ToDictionary(g => g.Key, g => g.Select(r => r.TrackerAchievementId).Distinct().ToArray());
            // The map is built once and kept; the test builds it from the fixture and puts the old one back.
            FieldInfo cache = typeof(Achievements).GetField("trackerGoalsByItem", BindingFlags.Static | BindingFlags.NonPublic)!;
            object before = cache.GetValue(null);
            try
            {
                GameTables.UseForTests(KeyedClientTable<RecipesRow>.Load(folder));
                cache.SetValue(null, null);
                var now = Private.Call<Dictionary<uint, uint[]>>(typeof(Achievements), "get_TrackerGoalsByItem");

                string Show(Dictionary<uint, uint[]> map) => string.Join(";", map.OrderBy(e => e.Key).Select(e => e.Key + ":" + string.Join(",", e.Value)));
                Assert.Equal(Show(expected), Show(now));
                Assert.Equal($"995001:{Goal};995002:{OtherGoal}", Show(now));
            }
            finally
            {
                cache.SetValue(null, before);
                GameTables.ResetForTests();
            }
        }
    }
}
