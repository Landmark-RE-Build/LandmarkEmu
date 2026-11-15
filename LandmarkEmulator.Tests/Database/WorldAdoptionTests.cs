using LandmarkEmulator.Database.World.Legacy;

namespace LandmarkEmulator.Tests.Database
{
    /// <summary>
    /// The decision table of the world database adoption (<see cref="WorldAdoption.Decide"/>, database split DB7), offline:
    /// a fake database server stands in for information_schema and the migration history. Every case of the plan is here
    /// (A: a pre-split world database adopted in place; B: moved from the pre-split database named by key, then adopted;
    /// C: a bare install's world rows imported from the character database's legacy_* tables), plus the shapes that must
    /// stop the start instead of being guessed at. The statements a plan runs are not tested here (no database); they are
    /// rehearsed on copies of the real databases (plan step DB13).
    /// </summary>
    public class WorldAdoptionTests
    {
        private const string Target = "lmemu_world_1";
        private const string Character = "lmemu_character";
        private const string LegacyWorld = "lmemu_world_dev";
        private const string Baseline = "20261113000000_WorldBaseline";

        private static readonly string[] WorldTables =
        [
            "chest_item", "world_prop", "claim", "claim_vendor_item", "world_area", "world_prop_setting", "world_prop_binding",
            "site_template_instance", "claim_permission",
        ];

        private static readonly string[] CharacterTables = ["character", "character_item", "guild", "mail", "template"];

        private static readonly string[] Chain = ["20220111035602_Init", "20261104094500_CharacterInventoryFilter", "20261105090000_CharacterNpcFlag"];

        /// <summary>A database server: databases, their tables with row counts, and their migration history rows.</summary>
        private sealed class FakeServer : IWorldSchema
        {
            public readonly Dictionary<string, Dictionary<string, long>> Databases = new(StringComparer.Ordinal);
            public readonly Dictionary<string, HashSet<string>> Histories = new(StringComparer.Ordinal);

            public FakeServer Database(string name, params (string Table, long Rows)[] tables)
            {
                Databases[name] = tables.ToDictionary(t => t.Table, t => t.Rows, StringComparer.Ordinal);
                return this;
            }

            /// <summary>Gives the database a history table with these ids.</summary>
            public FakeServer WithHistory(string name, params string[] ids)
            {
                Databases[name][WorldAdoption.HistoryTable] = ids.Length;
                Histories[name] = new HashSet<string>(ids, StringComparer.Ordinal);
                return this;
            }

            public bool DatabaseExists(string database) => Databases.ContainsKey(database);
            public IReadOnlySet<string> Tables(string database)
                => Databases.TryGetValue(database, out var t) ? new HashSet<string>(t.Keys, StringComparer.Ordinal) : new HashSet<string>();
            public IReadOnlySet<string> History(string database)
                => Histories.TryGetValue(database, out var h) ? h : new HashSet<string>();
            public long Rows(string database, string table) => Databases[database][table];
        }

        private static AdoptionNames Names(bool imports = true, string legacyWorld = LegacyWorld, string target = Target) => new()
        {
            Target = target,
            Character = Character,
            LegacyWorld = legacyWorld,
            ImportsLegacy = imports,
            WorldTables = WorldTables,
            CharacterTables = CharacterTables,
            LegacyChain = Chain,
            Baseline = Baseline,
            WorldMigrations = [Baseline, LaterWorldMigration],
            MovedTables = [Moved],
        };

        /// <summary>The table a later world migration took over from the character context (DB9).</summary>
        private const string Moved = "gallery_comment";

        /// <summary>A world migration after the baseline (the world's definition tables).</summary>
        private const string LaterWorldMigration = "20261114090000_DefinitionTables";

        /// <summary>A pre-split world database: every world and character table (with the given rows), the character history.</summary>
        private static (string, long)[] PreSplit(long worldRows = 4, long characterRows = 0)
            => WorldTables.Select(t => (t, worldRows)).Concat(CharacterTables.Select(t => (t, characterRows))).ToArray();

        /// <summary>The character database after its split migration: legacy_* world tables with these rows.</summary>
        private static FakeServer WithCharacter(FakeServer server, long legacyRows = 0, params string[] withRows)
        {
            server.Database(Character, CharacterTables.Select(t => (t, 10L))
                .Concat(WorldTables.Select(t => (WorldAdoption.LegacyPrefix + t, withRows.Length == 0 ? legacyRows : withRows.Contains(t) ? legacyRows : 0L)))
                .ToArray());
            return server.WithHistory(Character, [.. Chain, "20261113100000_SplitWorldTables"]);
        }

        [Fact]
        public void CaseA_PreSplitWorldDatabase_RenamesItsEmptyCharacterTables()
        {
            var server = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, Chain));
            AdoptionPlan plan = WorldAdoption.Decide(server, Names());
            Assert.Equal(AdoptionCase.AdoptInPlace, plan.Case);
            Assert.Equal("character, character_item, guild, mail, template", string.Join(", ", plan.RenameToLegacy));
            Assert.Empty(plan.KeptNotEmpty);
        }

        [Fact]
        public void CaseA_BehindOnTheChain_IsStillAdoptedInPlace()
        {
            var server = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, Chain[0]));
            Assert.Equal(AdoptionCase.AdoptInPlace, WorldAdoption.Decide(server, Names()).Case);
        }

        [Fact]
        public void CaseA_ACharacterTableWithRows_IsKept()
        {
            var server = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, Chain));
            server.Databases[Target]["mail"] = 3;
            AdoptionPlan plan = WorldAdoption.Decide(server, Names());
            Assert.Equal("mail", string.Join(", ", plan.KeptNotEmpty));
            Assert.False(plan.RenameToLegacy.Contains("mail"), "a table with rows is not renamed");
        }

        [Fact]
        public void CaseA_ATableAndItsLegacyCopy_StopsTheStart()
        {
            var server = WithCharacter(new FakeServer().Database(Target, [.. PreSplit(), ("legacy_guild", 0)]).WithHistory(Target, Chain));
            Assert.Throws<InvalidOperationException>(() => WorldAdoption.Decide(server, Names()));
        }

        [Fact]
        public void AdoptedWorldDatabase_IsUpToDate()
        {
            var server = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, [.. Chain, Baseline]), legacyRows: 5);
            Assert.Equal(AdoptionCase.UpToDate, WorldAdoption.Decide(server, Names()).Case);
        }

        [Fact]
        public void CaseB_MissingWorldDatabase_MovesThePreSplitOneByKey()
        {
            var server = WithCharacter(new FakeServer().Database(LegacyWorld, PreSplit()).WithHistory(LegacyWorld, Chain));
            AdoptionPlan plan = WorldAdoption.Decide(server, Names());
            Assert.Equal(AdoptionCase.MoveThenAdopt, plan.Case);
            Assert.Equal(LegacyWorld, plan.MoveFrom);
            Assert.Equal(string.Join(", ", server.Tables(LegacyWorld).Order(StringComparer.Ordinal)), string.Join(", ", plan.TablesToMove));
            Assert.True(plan.TablesToMove.Contains(WorldAdoption.HistoryTable), "the history moves with the tables");
        }

        [Fact]
        public void CaseB_EmptyWorldDatabase_MovesThePreSplitOne()
        {
            var server = WithCharacter(new FakeServer().Database(Target).WithHistory(Target)
                .Database(LegacyWorld, PreSplit()).WithHistory(LegacyWorld, Chain));
            Assert.Equal(AdoptionCase.MoveThenAdopt, WorldAdoption.Decide(server, Names()).Case);
        }

        [Fact]
        public void CaseB_AfterTheMove_IsCaseA()
        {
            var server = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, Chain).Database(LegacyWorld));
            Assert.Equal(AdoptionCase.AdoptInPlace, WorldAdoption.Decide(server, Names()).Case);
        }

        [Fact]
        public void CaseB_ALegacyDatabaseThatIsNoWorldDatabase_StopsTheStart()
        {
            var server = WithCharacter(new FakeServer().Database(LegacyWorld, ("something", 1)));
            Assert.Throws<InvalidOperationException>(() => WorldAdoption.Decide(server, Names()));
        }

        [Fact]
        public void CaseB_TheLegacyNameIsTheTarget_IsNoMove()
        {
            var server = WithCharacter(new FakeServer());
            Assert.Equal(AdoptionCase.Fresh, WorldAdoption.Decide(server, Names(legacyWorld: Target)).Case);
        }

        [Fact]
        public void CaseC_BareInstall_ImportsTheLegacyTablesWithRows()
        {
            var server = WithCharacter(new FakeServer(), 3, "claim", "world_prop", "claim_permission");
            AdoptionPlan plan = WorldAdoption.Decide(server, Names(legacyWorld: null));
            Assert.Equal(AdoptionCase.FreshThenImport, plan.Case);
            Assert.Equal("world_prop, claim, claim_permission", string.Join(", ", plan.ImportTables));
        }

        [Fact]
        public void CaseC_OnlyTheImportingWorld_Imports()
        {
            var server = WithCharacter(new FakeServer(), 3);
            Assert.Equal(AdoptionCase.Fresh, WorldAdoption.Decide(server, Names(imports: false, legacyWorld: null)).Case);
        }

        [Fact]
        public void CaseC_StoppedBeforeTheCopy_ImportsOnTheNextStart()
        {
            var server = WithCharacter(new FakeServer().Database(Target, WorldTables.Select(t => (t, 0L)).ToArray()).WithHistory(Target, Baseline), 3);
            Assert.Equal(AdoptionCase.FreshThenImport, WorldAdoption.Decide(server, Names(legacyWorld: null)).Case);
        }

        /// <summary>
        /// The same when the stopped start had also applied the world migrations after the baseline (they run before
        /// the copy): the history holds world migrations only, so the copy still runs; a character id there does not.
        /// </summary>
        [Fact]
        public void CaseC_StoppedAfterTheLaterWorldMigrations_ImportsOnTheNextStart()
        {
            var server = WithCharacter(new FakeServer().Database(Target, WorldTables.Select(t => (t, 0L)).ToArray())
                .WithHistory(Target, Baseline, LaterWorldMigration), legacyRows: 3);
            Assert.Equal(AdoptionCase.FreshThenImport, WorldAdoption.Decide(server, Names(legacyWorld: null)).Case);
            server.WithHistory(Target, Baseline, LaterWorldMigration, Chain[0]);
            Assert.Equal(AdoptionCase.UpToDate, WorldAdoption.Decide(server, Names(legacyWorld: null)).Case);
        }

        [Fact]
        public void CaseC_Imported_IsUpToDate()
        {
            var server = WithCharacter(new FakeServer().Database(Target, WorldTables.Select(t => (t, 3L)).ToArray())
                .WithHistory(Target, Baseline, WorldAdoption.ImportMarker(Baseline)), 3);
            Assert.Equal(AdoptionCase.UpToDate, WorldAdoption.Decide(server, Names(legacyWorld: null)).Case);
            server.Databases[Target]["claim"] = 0;
            Assert.Equal(AdoptionCase.UpToDate, WorldAdoption.Decide(server, Names(legacyWorld: null)).Case);
        }

        // ---- the moved table (gallery_comment, DB9) ----------------------------------------------------------------

        /// <summary>A pre-split world database's empty gallery_comment (the character chain made it) becomes legacy_*.</summary>
        [Fact]
        public void CaseA_TheMovedTablesEmptyCopy_IsRenamedToLegacy()
        {
            var server = WithCharacter(new FakeServer().Database(Target, [.. PreSplit(), (Moved, 0L)]).WithHistory(Target, Chain));
            AdoptionPlan plan = WorldAdoption.Decide(server, Names());
            Assert.Equal(AdoptionCase.AdoptInPlace, plan.Case);
            Assert.Equal("character, character_item, gallery_comment, guild, mail, template", string.Join(", ", plan.RenameToLegacy));
        }

        /// <summary>A pre-split world database's gallery_comment with rows was never written by a world: the start stops.</summary>
        [Fact]
        public void CaseA_TheMovedTableWithRows_StopsTheStart()
        {
            var server = WithCharacter(new FakeServer().Database(Target, [.. PreSplit(), (Moved, 2L)]).WithHistory(Target, Chain));
            Assert.Contains("adopt it by hand", Assert.Throws<InvalidOperationException>(() => WorldAdoption.Decide(server, Names())).Message);
        }

        /// <summary>An adopted world database with the moved table, and the character database's legacy copy with these rows.</summary>
        private static FakeServer Moving(long legacyRows, long worldRows, params string[] history)
        {
            var server = WithCharacter(new FakeServer().Database(Target, [.. WorldTables.Select(t => (t, 1L)), (Moved, worldRows)])
                .WithHistory(Target, history.Length == 0 ? [Baseline, LaterWorldMigration] : history));
            server.Databases[Character][WorldAdoption.LegacyPrefix + Moved] = legacyRows;
            return server;
        }

        /// <summary>
        /// The importing world copies the character database's legacy gallery comments once: copy while the world table
        /// is empty and the marker is missing; only the marker when the table already holds rows (case C copied them);
        /// nothing once marked, nothing without legacy rows, nothing for any other world.
        /// </summary>
        [Fact]
        public void MovedImports_CopyTheLegacyRowsOnce_OnTheImportingWorldOnly()
        {
            string marker = WorldAdoption.MovedMarker(Baseline, Moved);
            Assert.Equal("20261113000000_WorldBaseline_LegacyImport_gallery_comment", marker);
            Assert.True(marker.Length <= 150, "fits __EFMigrationsHistory.MigrationId");

            MovedImportPlan copy = WorldAdoption.MovedImports(Moving(legacyRows: 7, worldRows: 0), Names());
            Assert.Equal(Moved, string.Join(", ", copy.Copy));
            Assert.Empty(copy.MarkOnly);

            MovedImportPlan mark = WorldAdoption.MovedImports(Moving(legacyRows: 7, worldRows: 7), Names());
            Assert.Empty(mark.Copy);
            Assert.Equal(Moved, string.Join(", ", mark.MarkOnly));

            Assert.Empty(WorldAdoption.MovedImports(Moving(7, 0, Baseline, LaterWorldMigration, marker), Names()).Copy);
            Assert.Empty(WorldAdoption.MovedImports(Moving(7, 0, Baseline, LaterWorldMigration, marker), Names()).MarkOnly);
            Assert.Empty(WorldAdoption.MovedImports(Moving(0, 0), Names()).Copy);
            Assert.Empty(WorldAdoption.MovedImports(Moving(7, 0), Names(imports: false)).Copy);
        }

        /// <summary>
        /// Case C (a bare install's first start) copies gallery_comment with the other world tables, as a world table with
        /// legacy rows; the moved-table step then only marks it.
        /// </summary>
        [Fact]
        public void CaseC_ImportsTheMovedTableWithTheOthers()
        {
            var server = WithCharacter(new FakeServer(), 3);
            server.Databases[Character][WorldAdoption.LegacyPrefix + Moved] = 4;
            AdoptionNames names = Names(legacyWorld: null) with { WorldTables = [.. WorldTables, Moved] };
            AdoptionPlan plan = WorldAdoption.Decide(server, names);
            Assert.Equal(AdoptionCase.FreshThenImport, plan.Case);
            Assert.Contains(Moved, plan.ImportTables);
        }

        // ---- a legacy world database left behind (the warning) -----------------------------------------------------

        /// <summary>The plan and the warning (or null) for this server and names, as WorldDatabase.Migrate's first step sees them.</summary>
        private static (AdoptionPlan Plan, string Warning) Start(FakeServer server, AdoptionNames names)
        {
            AdoptionPlan plan = WorldAdoption.Decide(server, names);
            return (plan, WorldAdoption.LegacyWorldNotMoved(server, names, plan));
        }

        private static void AssertWarns(string warning, AdoptionCase expected)
        {
            Assert.NotNull(warning);
            Assert.Contains(Target, warning);
            Assert.Contains(LegacyWorld, warning);
            Assert.Contains("NOT moved", warning);
            Assert.Contains("still holds", warning);
            Assert.Contains(expected.ToString(), warning);
            Assert.Contains($"drop {Target} and start again", warning);
        }

        /// <summary>
        /// This world's database is already adopted (an earlier start did it, e.g. case C with a wrong legacy name) while
        /// the legacy database still holds a pre-split world: the start is UpToDate and moves nothing, as before, but now
        /// warns, naming both databases and the legacy world rows.
        /// </summary>
        [Fact]
        public void AnAdoptedTarget_WithTheLegacyDatabaseStillFull_Warns()
        {
            var server = WithCharacter(new FakeServer()
                .Database(Target, WorldTables.Select(t => (t, 2L)).ToArray()).WithHistory(Target, Baseline, WorldAdoption.ImportMarker(Baseline))
                .Database(LegacyWorld, PreSplit(worldRows: 3)).WithHistory(LegacyWorld, Chain));
            (AdoptionPlan plan, string warning) = Start(server, Names());
            Assert.Equal(AdoptionCase.UpToDate, plan.Case);
            AssertWarns(warning, AdoptionCase.UpToDate);
            Assert.Contains("claim 3", warning);
            Assert.Contains($"{server.Tables(LegacyWorld).Count} table(s)", warning);
        }

        /// <summary>This world's database is itself a pre-split one: adopted in place, the legacy one is left behind.</summary>
        [Fact]
        public void APreSplitTarget_WithTheLegacyDatabaseStillFull_Warns()
        {
            var server = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, Chain)
                .Database(LegacyWorld, PreSplit()).WithHistory(LegacyWorld, Chain));
            (AdoptionPlan plan, string warning) = Start(server, Names());
            Assert.Equal(AdoptionCase.AdoptInPlace, plan.Case);
            AssertWarns(warning, AdoptionCase.AdoptInPlace);
        }

        /// <summary>Case C stopped before its copy (the target holds only the baseline): the import runs again, and the
        /// legacy database that holds tables is not moved, so it warns too.</summary>
        [Fact]
        public void ACaseCTarget_WithALegacyDatabaseThatHoldsTables_Warns()
        {
            var server = WithCharacter(new FakeServer().Database(Target, WorldTables.Select(t => (t, 0L)).ToArray()).WithHistory(Target, Baseline)
                .Database(LegacyWorld, PreSplit(worldRows: 0)).WithHistory(LegacyWorld, Chain), 3);
            (AdoptionPlan plan, string warning) = Start(server, Names());
            Assert.Equal(AdoptionCase.FreshThenImport, plan.Case);
            AssertWarns(warning, AdoptionCase.FreshThenImport);
            Assert.Contains("no world table with rows", warning);
        }

        /// <summary>No warning when the legacy database is moved, already emptied by the move, missing, unnamed, or this
        /// world's or the character database.</summary>
        [Fact]
        public void NoWarning_WhenNothingIsLeftBehind()
        {
            var moving = WithCharacter(new FakeServer().Database(LegacyWorld, PreSplit()).WithHistory(LegacyWorld, Chain));
            (AdoptionPlan plan, string warning) = Start(moving, Names());
            Assert.Equal(AdoptionCase.MoveThenAdopt, plan.Case);
            Assert.Null(warning);

            var moved = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, Chain).Database(LegacyWorld));
            Assert.Null(Start(moved, Names()).Warning);
            var adopted = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, [.. Chain, Baseline]).Database(LegacyWorld));
            Assert.Null(Start(adopted, Names()).Warning);

            var missing = WithCharacter(new FakeServer().Database(Target, PreSplit()).WithHistory(Target, [.. Chain, Baseline]));
            Assert.Null(Start(missing, Names()).Warning);
            Assert.Null(Start(missing, Names(legacyWorld: null)).Warning);
            Assert.Null(Start(missing, Names(legacyWorld: Target)).Warning);
            Assert.Null(Start(missing, Names(legacyWorld: Character)).Warning);
        }

        [Fact]
        public void NothingAnywhere_IsFresh()
        {
            var server = WithCharacter(new FakeServer());
            Assert.Equal(AdoptionCase.Fresh, WorldAdoption.Decide(server, Names()).Case);
            server.Database(Target).WithHistory(Target);
            Assert.Equal(AdoptionCase.Fresh, WorldAdoption.Decide(server, Names()).Case);
        }

        [Fact]
        public void TheCharacterDatabaseAsWorldDatabase_StopsTheStart()
        {
            var server = WithCharacter(new FakeServer());
            Assert.Throws<InvalidOperationException>(() => WorldAdoption.Decide(server, Names(target: Character)));
            Assert.Throws<InvalidOperationException>(() => WorldAdoption.Decide(server, Names(target: "")));
        }

        [Fact]
        public void TablesWithoutAHistory_StopTheStart()
        {
            var server = WithCharacter(new FakeServer().Database(Target, ("claim", 2)));
            Assert.Throws<InvalidOperationException>(() => WorldAdoption.Decide(server, Names()));
        }
    }
}
