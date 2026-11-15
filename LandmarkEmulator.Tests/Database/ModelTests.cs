using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace LandmarkEmulator.Tests.Database
{
    /// <summary>
    /// The database safety net of the server rework (docs/refactor-plan.md, Part 1: structure only). Before the
    /// database code is reorganised (a shared base class for the three databases, one configuration class per table, the
    /// world tables moving into their own context and database), these tests pin what the EF Core models describe
    /// today, so every structural step can prove it changed nothing:
    /// <list type="bullet">
    /// <item><b>No pending model changes</b> (<see cref="Model_HasNoPendingChanges"/>): the model the code builds equals
    /// the last migration's model snapshot. A drift means a migration is missing (or the snapshot was hand-edited
    /// wrongly), and <c>Database.Migrate()</c> would refuse to run on a real server.</item>
    /// <item><b>Model goldens</b> (<see cref="Model_EveryEntity_MatchesItsGolden"/>): EF Core's own long description of
    /// every entity (table, columns with their types, defaults and nullability, keys, indexes, relations, annotations),
    /// one text file per entity: <c>Golden/Database/&lt;Context&gt;/&lt;Entity&gt;.txt</c>. Moving an entity's
    /// configuration into its own class, or into another project, must leave its file byte-identical.</item>
    /// <item><b>DDL goldens</b> (<see cref="CreateScript_MatchesItsGolden"/>): the SQL EF Core would run to create the
    /// whole database from nothing (<c>GenerateCreateScript()</c>), per context:
    /// <c>Golden/Database/&lt;Context&gt;/_CreateScript.txt</c>. This is the reference the world split compares its new
    /// baseline migration against, table by table.</item>
    /// <item><b>Migration lists</b> (<see cref="Migrations_InOrder_MatchTheirGolden"/>): the ordered migration ids each
    /// context knows (<c>_Migrations.txt</c>). A migration that disappears, is renamed or changes place is a schema
    /// history change for every existing database, not a structural step.</item>
    /// <item>The model-level part (<c>_Model.txt</c>: model annotations and the list of entities with their tables), so
    /// a new or removed entity shows up in one small diff; and a check that no entity golden is left over for an entity
    /// the model no longer has.</item>
    /// </list>
    ///
    /// <para><b>Contexts.</b> <c>Auth</c> (<c>AuthContext</c>, lmemu_auth), <c>Character</c> (<c>CharacterContext</c>,
    /// lmemu_character), <c>Social</c> (<c>SocialContext</c>, the social service's lmemu_social) and <c>World</c>
    /// (<c>WorldContext</c>, each world's own database; its tables left <c>CharacterContext</c> with the database split).
    /// A world server also runs <c>CharacterContext</c> on its own world database connection (<c>DatabaseType.World</c>)
    /// for the pre-split part of the chain: that model is checked to be the same as the character one, and the
    /// migrations it may apply there have their own golden (<c>Golden/Database/CharacterOnWorldConnection/_Migrations.txt</c>),
    /// which stops before the split. The commerce and world-channel stores are not EF Core contexts (they create their tables
    /// with plain SQL), so there is nothing of theirs here.</para>
    ///
    /// <para><b>Offline.</b> No test opens a database connection: the contexts are built by
    /// <see cref="DatabaseOffline"/> with the MySQL provider and a fixed MariaDB 11.4 server version.</para>
    ///
    /// <para><b>Re-recording.</b> Only on a commit that has not changed product code, as its own tests-only commit:
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=Database.ModelTests tools/refactor/buildq.sh test</c>, review
    /// <c>git diff LandmarkEmulator.Tests/Golden/Database</c>, then run once without the variable (see
    /// <see cref="Golden"/>). A deliberate schema change (a new migration) re-records these files in the same commit as
    /// the migration, and the diff then shows exactly what the migration changes.</para>
    /// </summary>
    public sealed class ModelTests
    {
        /// <summary>One row per context: its golden folder name (<see cref="DatabaseOffline.ContextNames"/>).</summary>
        public static IEnumerable<object[]> Contexts => DatabaseOffline.ContextNames.Select(name => new object[] { name });

        /// <summary>Golden folder of one context.</summary>
        private static string Folder(string context) => "Database/" + context;

        /// <summary>
        /// The model the code builds has no change against the latest model snapshot in Migrations/. This is
        /// <c>HasPendingModelChanges()</c>, the same check <c>dotnet ef migrations has-pending-model-changes</c> makes and
        /// the one <c>Database.Migrate()</c> warns (EF Core 9: throws) about. On failure the message lists the
        /// operations a new migration would contain.
        /// </summary>
        [Theory]
        [MemberData(nameof(Contexts))]
        public void Model_HasNoPendingChanges(string context)
        {
            using DbContext db = DatabaseOffline.Create(context);
            if (db.Database.HasPendingModelChanges())
                Assert.Fail($"{db.GetType().Name}: the model differs from Migrations/{db.GetType().Name}ModelSnapshot.cs; a new "
                    + "migration would contain:\n  " + string.Join("\n  ", PendingOperations(db)));
        }

        /// <summary>The same for the character context built on a world's own database connection.</summary>
        [Fact]
        public void Model_HasNoPendingChanges_CharacterOnWorldConnection()
        {
            using DbContext db = DatabaseOffline.CreateCharacterOnWorldConnection();
            if (db.Database.HasPendingModelChanges())
                Assert.Fail("CharacterContext (world connection): the model differs from its snapshot:\n  "
                    + string.Join("\n  ", PendingOperations(db)));
        }

        /// <summary>
        /// Every entity's long debug description (<c>IEntityType.ToDebugString(MetadataDebugStringOptions.LongDefault)</c>,
        /// the per-entity part of <c>Model.ToDebugString(LongDefault)</c>) equals its golden
        /// <c>Golden/Database/&lt;Context&gt;/&lt;Entity&gt;.txt</c>. The description covers the table, every property
        /// (CLR type, column name and type, nullability, default value or SQL, value generation), keys, foreign keys,
        /// navigations, indexes and annotations. One file per entity keeps the diff of a change to one table small.
        /// The dump is taken from the <b>design-time</b> model (<see cref="DatabaseOffline.DesignTimeModel"/>), not from
        /// <c>context.Model</c>: the run-time model EF Core hands out leaves out the annotations only migrations need
        /// (for example the social tables' column collations, <c>UseCollation</c>), and those are exactly what a
        /// configuration move could lose without any query noticing. The design-time model is the one migrations,
        /// <c>HasPendingModelChanges()</c> and <c>GenerateCreateScript()</c> work from. EF Core's convention bookkeeping
        /// annotations are left out of the dump (<see cref="DatabaseOffline.Dump"/>).
        /// Also fails when the folder holds an entity golden the model no longer has (an entity was removed or renamed:
        /// delete or re-record the file on purpose).
        /// </summary>
        [Theory]
        [MemberData(nameof(Contexts))]
        public void Model_EveryEntity_MatchesItsGolden(string context)
        {
            using DbContext db = DatabaseOffline.Create(context);
            List<IEntityType> entities = DatabaseOffline.EntityTypes(DatabaseOffline.DesignTimeModel(db));
            Assert.NotEmpty(entities, $"{context}: the model has no entities");
            foreach (IEntityType entity in entities)
                Golden.MatchText($"{Folder(context)}/{DatabaseOffline.GoldenName(entity)}",
                    DatabaseOffline.Dump(entity),
                    $"EF Core model of {db.GetType().Name} entity {entity.DisplayName()} (table {entity.GetTableName()}): "
                    + "IEntityType.ToDebugString(LongDefault) of the design-time model, MySQL provider, MariaDB 11.4. "
                    + "Tests/Database/ModelTests.cs.");

            if (Golden.Recording)
                return;
            var expected = entities.Select(DatabaseOffline.GoldenName).ToHashSet(StringComparer.Ordinal);
            string folder = Path.Combine(Golden.Folder, "Database", context);
            List<string> leftOver = Directory.EnumerateFiles(folder, "*.txt")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => !name.StartsWith('_') && !expected.Contains(name))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
            Assert.Empty(leftOver, $"{context}: entity goldens without an entity in the model (removed or renamed entity?)");
        }

        /// <summary>
        /// The model-level part of <c>context.Model.ToDebugString(LongDefault)</c>: the model's own annotations (the
        /// provider's defaults such as character set and collation handling, the EF Core product version, max identifier
        /// length) and the list of entities with their tables, in one small file, <c>_Model.txt</c>. Adding, removing or
        /// re-tabling an entity shows here in one line.
        /// </summary>
        [Theory]
        [MemberData(nameof(Contexts))]
        public void Model_Summary_MatchesItsGolden(string context)
        {
            using DbContext db = DatabaseOffline.Create(context);
            Golden.MatchText($"{Folder(context)}/_Model", ModelSummary(DatabaseOffline.DesignTimeModel(db)),
                $"Model-level annotations and entity list of {db.GetType().Name} (MySQL provider, MariaDB 11.4). "
                + "Tests/Database/ModelTests.cs.");
        }

        /// <summary>
        /// The whole create script of each context (<c>context.Database.GenerateCreateScript()</c>: every
        /// <c>CREATE TABLE</c> with its columns, keys, indexes and foreign keys, as Pomelo writes it for MariaDB 11.4),
        /// <c>_CreateScript.txt</c>. This is the schema a fresh database gets from the model; the world split later diffs
        /// its new world baseline against the world tables of this script.
        /// </summary>
        [Theory]
        [MemberData(nameof(Contexts))]
        public void CreateScript_MatchesItsGolden(string context)
        {
            using DbContext db = DatabaseOffline.Create(context);
            Golden.MatchText($"{Folder(context)}/_CreateScript", db.Database.GenerateCreateScript(),
                $"DDL of {db.GetType().Name}: Database.GenerateCreateScript(), MySQL provider (Pomelo), MariaDB 11.4. "
                + "Tests/Database/ModelTests.cs.");
        }

        /// <summary>
        /// The ids of every migration the context's assembly holds, in the order EF Core applies them
        /// (<c>Database.GetMigrations()</c>), one per line: <c>_Migrations.txt</c>.
        /// </summary>
        [Theory]
        [MemberData(nameof(Contexts))]
        public void Migrations_InOrder_MatchTheirGolden(string context)
        {
            using DbContext db = DatabaseOffline.Create(context);
            List<string> migrations = db.Database.GetMigrations().ToList();
            Assert.NotEmpty(migrations, $"{context}: no migrations found");
            Golden.MatchText($"{Folder(context)}/_Migrations", string.Join("\n", migrations),
                $"Migrations of {db.GetType().Name} in apply order (Database.GetMigrations()). Tests/Database/ModelTests.cs.");
        }

        /// <summary>
        /// The character context on a world's own database connection (<c>DatabaseType.World</c>): the migrations
        /// <c>WorldDatabase.Migrate</c> may apply on that connection (<see cref="WorldDatabase.LegacyChain"/>), as its own
        /// golden. Since the database split it stops at the last migration before the split
        /// (<see cref="WorldDatabase.LastLegacyCharacterMigration"/>), so the split's table renames never run inside a
        /// world database; the list itself is unchanged.
        /// </summary>
        [Fact]
        public void Migrations_CharacterOnWorldConnection_MatchTheirGolden()
        {
            using DbContext db = DatabaseOffline.CreateCharacterOnWorldConnection();
            List<string> migrations = WorldDatabase.LegacyChain(db.Database.GetMigrations());
            Assert.NotEmpty(migrations, "world connection: no migrations found");
            Golden.MatchText("Database/CharacterOnWorldConnection/_Migrations", string.Join("\n", migrations),
                "Migrations CharacterContext applies on a world's own database connection (DatabaseType.Zone), in "
                + "apply order. Tests/Database/ModelTests.cs.");
        }

        /// <summary>
        /// The world connection's part of the character chain (<see cref="WorldDatabase.LegacyChain"/>, what
        /// <c>WorldDatabase.Migrate</c> may apply there) ends at <see cref="WorldDatabase.LastLegacyCharacterMigration"/>
        /// and never holds a character migration after it (the split of the character database, SplitWorldTables, or
        /// anything later), whatever the character context's own list holds.
        /// </summary>
        [Fact]
        public void WorldConnection_NeverGetsACharacterMigrationAfterTheLegacyChain()
        {
            using DbContext db = DatabaseOffline.CreateCharacterOnWorldConnection();
            List<string> all = db.Database.GetMigrations().ToList();
            List<string> chain = WorldDatabase.LegacyChain(all);
            Assert.Equal(WorldDatabase.LastLegacyCharacterMigration, chain[^1], "last migration of the world connection's chain");
            Assert.Equal(string.Join("\n", all.Take(chain.Count)), string.Join("\n", chain), "the chain is the start of the character list");
            Assert.Empty(chain.Where(m => string.CompareOrdinal(m, WorldDatabase.LastLegacyCharacterMigration) > 0 || m.EndsWith("_SplitWorldTables", StringComparison.Ordinal)),
                "character migrations after the legacy chain on the world connection");
            Assert.Throws<InvalidOperationException>(() => WorldDatabase.LegacyChain(all.Where(m => m != WorldDatabase.LastLegacyCharacterMigration)));
        }

        /// <summary>
        /// The character context on a world connection builds the same model and the same create script as on the
        /// character connection (the connection type only picks the connection string), so its entity and DDL goldens
        /// are the character ones and are not stored twice.
        /// </summary>
        [Fact]
        public void CharacterOnWorldConnection_HasTheCharacterModel()
        {
            using DbContext character = DatabaseOffline.Create("Character");
            using DbContext world = DatabaseOffline.CreateCharacterOnWorldConnection();
            Assert.Equal(DatabaseOffline.DesignTimeModel(character).ToDebugString(MetadataDebugStringOptions.LongDefault),
                DatabaseOffline.DesignTimeModel(world).ToDebugString(MetadataDebugStringOptions.LongDefault),
                "design-time model debug strings differ");
            Assert.Equal(character.Model.ToDebugString(MetadataDebugStringOptions.LongDefault),
                world.Model.ToDebugString(MetadataDebugStringOptions.LongDefault), "runtime model debug strings differ");
            Assert.Equal(character.Database.GenerateCreateScript(), world.Database.GenerateCreateScript(),
                "create scripts differ");
        }

        // ------------------------------------------------------------------------------------------- world split

        /// <summary>The nine world tables, which moved from CharacterContext into WorldContext (database split).</summary>
        private static readonly string[] WorldTables =
        [
            "chest_item", "claim", "claim_permission", "claim_vendor_item", "site_template_instance", "world_area",
            "world_prop", "world_prop_binding", "world_prop_setting",
        ];

        /// <summary>
        /// The tables WorldContext gained after the split, with the migration that made them: the world's definition
        /// tables (DefinitionTables) and gallery_comment, moved from CharacterContext (GalleryComment; DB9).
        /// </summary>
        private static readonly string[] AddedWorldTables = ["definition", "definition_history", "definition_kind", "gallery_comment"];

        /// <summary>
        /// WorldContext maps exactly the nine world tables and the ones it gained since (<see cref="AddedWorldTables"/>), and
        /// CharacterContext none of them (the split migration SplitWorldTables took the nine out of it). The world entities' models are pinned by <c>Golden/Database/World/</c>,
        /// recorded when they were proven equal to the CharacterContext entities they came from (database split DB4).
        /// </summary>
        [Fact]
        public void WorldTables_AreWorldContextsOnly()
        {
            using DbContext world = DatabaseOffline.Create("World");
            using DbContext character = DatabaseOffline.Create("Character");
            Assert.Equal(string.Join(", ", WorldTables.Concat(AddedWorldTables).Order(StringComparer.Ordinal)), string.Join(", ", DatabaseOffline.EntityTypes(DatabaseOffline.DesignTimeModel(world))
                .Select(e => e.GetTableName()).Order(StringComparer.Ordinal)), "tables of WorldContext");
            Assert.Empty(DatabaseOffline.EntityTypes(DatabaseOffline.DesignTimeModel(character)).Select(e => e.GetTableName())
                .Where(t => WorldTables.Contains(t) || AddedWorldTables.Contains(t) || t.StartsWith("legacy_", StringComparison.Ordinal)), "world tables in CharacterContext");
        }

        /// <summary>
        /// A fresh world database gets the world tables as WorldContext describes them: the WorldBaseline migration's
        /// CREATE TABLE / CREATE INDEX statements are exactly those of WorldContext's create script (whose golden,
        /// <c>World/_CreateScript.txt</c>, was proven equal to the legacy DDL of these tables when it was recorded).
        /// </summary>
        [Fact]
        public void WorldBaseline_CreatesTheWorldContextTables()
        {
            using DbContext world = DatabaseOffline.Create("World");
            List<string> created = Statements(world.Database.GenerateCreateScript())
                .Where(s => s.StartsWith("CREATE ", StringComparison.Ordinal) && WorldTables.Contains(TableOf(s))).Order(StringComparer.Ordinal).ToList();
            Assert.Equal(WorldTables.Length, created.Count(s => s.StartsWith("CREATE TABLE", StringComparison.Ordinal)), "tables in the create script");
            string baseline = world.GetService<IMigrator>().GenerateScript(null, "20261113000000_WorldBaseline");
            List<string> migrated = Statements(baseline)
                .Where(s => s.StartsWith("CREATE ", StringComparison.Ordinal) && WorldTables.Contains(TableOf(s)))
                .Order(StringComparer.Ordinal).ToList();
            Assert.Equal(string.Join("\n\n", created), string.Join("\n\n", migrated), "WorldBaseline's tables and indexes vs WorldContext");
        }

        /// <summary>
        /// The migrations after WorldBaseline create the tables WorldContext gained (<see cref="AddedWorldTables"/>) exactly
        /// as the model describes them: their CREATE TABLE / CREATE INDEX statements equal those of WorldContext's create
        /// script (golden <c>World/_CreateScript.txt</c>), and they make no other table.
        /// </summary>
        [Fact]
        public void LaterWorldMigrations_CreateTheAddedTables_AsTheModelDescribes()
        {
            using DbContext world = DatabaseOffline.Create("World");
            List<string> created = Statements(world.Database.GenerateCreateScript())
                .Where(s => s.StartsWith("CREATE ", StringComparison.Ordinal) && AddedWorldTables.Contains(TableOf(s))).Order(StringComparer.Ordinal).ToList();
            Assert.Equal(AddedWorldTables.Length, created.Count(s => s.StartsWith("CREATE TABLE", StringComparison.Ordinal)), "added tables in the create script");
            string later = world.GetService<IMigrator>().GenerateScript("20261113000000_WorldBaseline", null);
            List<string> migrated = Statements(later)
                .Where(s => s.StartsWith("CREATE ", StringComparison.Ordinal) && TableOf(s) != null).Order(StringComparer.Ordinal).ToList();
            Assert.Equal(string.Join("\n\n", created), string.Join("\n\n", migrated), "the later migrations' tables and indexes vs WorldContext");
        }

        /// <summary>
        /// WorldBaseline cannot be rolled back: an adopted world database (adoption cases A and B) has its tables with the
        /// world's rows without Up having made them, so its Down refuses instead of dropping them, and a down script to
        /// before it cannot be generated either.
        /// </summary>
        [Fact]
        public void WorldBaseline_Down_Refuses()
        {
            using DbContext world = DatabaseOffline.Create("World");
            IMigrationsAssembly assembly = world.GetService<IMigrationsAssembly>();
            Migration baseline = assembly.CreateMigration(assembly.Migrations["20261113000000_WorldBaseline"], world.Database.ProviderName);
            Assert.True(baseline.UpOperations.Count > 0, "WorldBaseline Up");
            NotSupportedException refused = Assert.Throws<NotSupportedException>(() => _ = baseline.DownOperations);
            Assert.Contains("cannot be rolled back", refused.Message);
            Assert.Throws<NotSupportedException>(() => world.GetService<IMigrator>().GenerateScript("20261113000000_WorldBaseline", "0"));
        }

        /// <summary>
        /// The character database's split migration (SplitWorldTables) only renames: each world table to
        /// <c>legacy_&lt;table&gt;</c> on the way up and back on the way down, and drops nothing.
        /// </summary>
        [Fact]
        public void SplitWorldTables_OnlyRenamesTheWorldTablesToLegacy()
        {
            using DbContext character = DatabaseOffline.Create("Character");
            IMigrationsAssembly assembly = character.GetService<IMigrationsAssembly>();
            string id = assembly.Migrations.Keys.Single(k => k.EndsWith("_SplitWorldTables", StringComparison.Ordinal));
            Migration split = assembly.CreateMigration(assembly.Migrations[id], character.Database.ProviderName);
            Assert.Equal(string.Join(", ", WorldTables.Select(t => t + " -> legacy_" + t)),
                string.Join(", ", split.UpOperations.Select(o => o is RenameTableOperation r ? $"{r.Name} -> {r.NewName}" : o.GetType().Name)),
                "SplitWorldTables Up");
            Assert.Equal(string.Join(", ", WorldTables.Select(t => "legacy_" + t + " -> " + t)),
                string.Join(", ", split.DownOperations.Select(o => o is RenameTableOperation r ? $"{r.Name} -> {r.NewName}" : o.GetType().Name)),
                "SplitWorldTables Down");
        }

        /// <summary>
        /// The character database's DB9 migration (GalleryCommentToWorld) only renames gallery_comment to
        /// legacy_gallery_comment (and back on the way down): the comments' rows stay, for the importing world's copy.
        /// The world side creates the same table (<see cref="WorldDatabase.MovedFromCharacter"/>), and its model is the one
        /// the character context had (its entity golden moved from <c>Character/</c> to <c>World/</c> unchanged).
        /// </summary>
        [Fact]
        public void GalleryCommentToWorld_OnlyRenamesTheTableToLegacy()
        {
            using DbContext character = DatabaseOffline.Create("Character");
            IMigrationsAssembly assembly = character.GetService<IMigrationsAssembly>();
            Migration moved = assembly.CreateMigration(assembly.Migrations["20261114100000_GalleryCommentToWorld"], character.Database.ProviderName);
            Assert.Equal("gallery_comment -> legacy_gallery_comment",
                string.Join(", ", moved.UpOperations.Select(o => o is RenameTableOperation r ? $"{r.Name} -> {r.NewName}" : o.GetType().Name)), "Up");
            Assert.Equal("legacy_gallery_comment -> gallery_comment",
                string.Join(", ", moved.DownOperations.Select(o => o is RenameTableOperation r ? $"{r.Name} -> {r.NewName}" : o.GetType().Name)), "Down");
            Assert.Equal("gallery_comment", string.Join(", ", WorldDatabase.MovedFromCharacter));
            using DbContext world = DatabaseOffline.Create("World");
            Assert.True(DatabaseOffline.EntityTypes(DatabaseOffline.DesignTimeModel(world)).Any(e => e.GetTableName() == "gallery_comment"), "WorldContext maps gallery_comment");
        }

        /// <summary>The statements of a SQL script (split at a <c>;</c> that ends a line), trimmed, empty ones left out.</summary>
        private static IEnumerable<string> Statements(string script)
            => Regex.Split(script.Replace("\r\n", "\n"), @";\n").Select(s => s.Trim()).Where(s => s.Length > 0);

        /// <summary>The table a CREATE TABLE / CREATE [UNIQUE] INDEX ... ON statement is about (null for others).</summary>
        private static string TableOf(string statement)
        {
            Match m = Regex.Match(statement, @"^CREATE TABLE `([^`]+)`|^CREATE (?:UNIQUE )?INDEX `[^`]+` ON `([^`]+)`");
            return !m.Success ? null : m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
        }

        // ------------------------------------------------------------------------------------------------ helpers

        /// <summary>
        /// The model's annotations (name: value, ordinal by name; convention bookkeeping left out) and one line per entity
        /// (<c>&lt;entity&gt; -&gt; &lt;table&gt;</c>), in <see cref="DatabaseOffline.EntityTypes"/> order.
        /// </summary>
        private static string ModelSummary(IModel model)
        {
            var text = new StringBuilder("Model annotations:\n");
            foreach (IAnnotation annotation in model.GetAnnotations()
                .Where(a => !DatabaseOffline.IsConventionBookkeeping(a.Name))
                .OrderBy(a => a.Name, StringComparer.Ordinal))
                text.Append("  ").Append(annotation.Name).Append(": ").Append(Convert.ToString(annotation.Value, CultureInfo.InvariantCulture)).Append('\n');
            text.Append("Entities:\n");
            foreach (IEntityType entity in DatabaseOffline.EntityTypes(model))
                text.Append("  ").Append(entity.DisplayName()).Append(" -> ").Append(entity.GetTableName() ?? "(no table)").Append('\n');
            return text.ToString();
        }

        /// <summary>
        /// What a new migration would contain (for a failure message only): the model differ run between the
        /// snapshot's model and the design-time model, as <c>HasPendingModelChanges()</c> does internally.
        /// </summary>
        private static IEnumerable<string> PendingOperations(DbContext db)
        {
            try
            {
                IModel snapshot = db.GetService<IMigrationsAssembly>().ModelSnapshot?.Model;
                if (snapshot is IMutableModel mutable)
                    snapshot = mutable.FinalizeModel();
                if (snapshot != null)
                    snapshot = db.GetService<IModelRuntimeInitializer>().Initialize(snapshot);
                IReadOnlyList<MigrationOperation> operations = db.GetService<IMigrationsModelDiffer>().GetDifferences(
                    snapshot?.GetRelationalModel(), db.GetService<IDesignTimeModel>().Model.GetRelationalModel());
                return operations.Select(Describe).ToList();
            }
            catch (Exception e)
            {
                return [$"(could not list the differences: {e.GetType().Name}: {e.Message})"];
            }
        }

        private static string Describe(MigrationOperation operation) => operation switch
        {
            ColumnOperation c => $"{operation.GetType().Name} {c.Table}.{c.Name} ({c.ColumnType}, nullable {c.IsNullable})",
            ITableMigrationOperation t => $"{operation.GetType().Name} on {t.Table}",
            _ => operation.GetType().Name
        };
    }
}
