// One world's own database (lmemu_world_<id>): docs/refactor-plan.md, "Database split".
using LandmarkEmulator.Database.Configuration;
using LandmarkEmulator.Database.World.Legacy;
using MySqlConnector;

namespace LandmarkEmulator.Database.World
{
    /// <summary>
    /// A world server's own data (build sites, props, chests, vendors, prop links, Area Tool volumes, placed designs,
    /// the world's definitions) through <see cref="WorldContext"/>: the world half of what <c>CharacterDatabase</c>
    /// used to reach through its world context and world saves, on the same connection and with the same queries. The
    /// world server reaches it as <c>Db.World</c>.
    /// </summary>
    public class WorldDatabase : LandmarkDatabase<WorldContext>
    {
        /// <summary>
        /// The last migration of the character context's chain that ever runs on a world database's connection. Before
        /// the split, a world database got every character migration (its tables are the character context's); the
        /// split migration of the character database (and anything after it) must never run there: the world
        /// database is adopted at this point instead.
        /// </summary>
        public const string LastLegacyCharacterMigration = "20261105090000_CharacterNpcFlag";

        /// <summary>
        /// The tables a world migration took over from the character context after the split (gallery_comment, step DB9),
        /// for <see cref="AdoptionNames.MovedTables"/>.
        /// </summary>
        public static readonly IReadOnlyList<string> MovedFromCharacter = ["gallery_comment"];

        private readonly ILegacyCharacterChain legacy;
        private readonly WorldAdoptionOptions options;

        /// <param name="legacy">The pre-split character context on this world's connection, for <see cref="Migrate"/>
        /// (null where nothing migrates, e.g. tests).</param>
        /// <param name="options">How a pre-split database is adopted (<see cref="WorldAdoption"/>); default: no legacy
        /// world database to move, no import.</param>
        public WorldDatabase(IDatabaseConfig config, ILegacyCharacterChain legacy = null, WorldAdoptionOptions options = null)
            : base(config, DatabaseType.World, "world")
        {
            this.legacy = legacy;
            this.options = options ?? new WorldAdoptionOptions();
        }

        /// <summary>
        /// The part of the character context's migrations (<paramref name="characterMigrations"/>, in apply order) that
        /// runs on a world database's connection: everything up to and including <see cref="LastLegacyCharacterMigration"/>.
        /// Throws when that migration is not in the list (the chain was renamed or cut: never guess).
        /// </summary>
        public static List<string> LegacyChain(IEnumerable<string> characterMigrations)
        {
            var chain = new List<string>();
            foreach (string migration in characterMigrations)
            {
                chain.Add(migration);
                if (migration == LastLegacyCharacterMigration)
                    return chain;
            }
            throw new InvalidOperationException($"The character migrations do not contain {LastLegacyCharacterMigration}, the "
                + "last one a world database may get.");
        }

        /// <summary>
        /// Brings this world's database up to date at start, under its <see cref="MigrationLock"/>: adopts a database made
        /// before the split (<see cref="WorldAdoption"/>: case A in place, case B moved from the pre-split database named
        /// by key, case C imported from a bare install's character database), then applies the world migrations. Every
        /// step is logged; an unexpected shape stops the start with the reason. A legacy world database that still holds
        /// tables but is not moved (this world's database already existed) is logged as a warning
        /// (<see cref="WorldAdoption.LegacyWorldNotMoved"/>).
        /// </summary>
        public override void Migrate()
        {
            if (legacy == null)
                throw new InvalidOperationException("WorldDatabase.Migrate needs the character context's migration chain (ILegacyCharacterChain).");
            string connectionString = config.GetConnectionString(WorldType).ConnectionString;
            using (MigrationLock.Acquire(connectionString, Log))
            using (var schema = new MySqlWorldSchema(connectionString))
            {
                AdoptionNames names = Names(connectionString);
                for (int step = 0; step < 3; step++)
                {
                    AdoptionPlan plan = WorldAdoption.Decide(schema, names);
                    if (plan.Case != AdoptionCase.UpToDate)
                        Log.Info($"World database {names.Target}: {plan.Case} ({plan.Reason}).");
                    if (step == 0 && WorldAdoption.LegacyWorldNotMoved(schema, names, plan) is string notMoved)
                        Log.Warn(notMoved);
                    switch (plan.Case)
                    {
                        case AdoptionCase.UpToDate:
                        case AdoptionCase.Fresh:
                            MigrateUnlocked(CreateContext, "world");
                            ImportMoved(schema, names);
                            return;

                        case AdoptionCase.MoveThenAdopt:
                            schema.CreateDatabase(names.Target);
                            foreach (string table in plan.TablesToMove)
                            {
                                long rows = schema.Rows(plan.MoveFrom, table);
                                schema.RenameTable(plan.MoveFrom, table, names.Target, table);
                                Log.Info($"Moved {plan.MoveFrom}.{table} to {names.Target}.{table} ({rows} row(s)).");
                            }
                            continue;   // now case A

                        case AdoptionCase.AdoptInPlace:
                            MigrateLegacyChain();
                            plan = WorldAdoption.Decide(schema, names);   // the chain may have added tables
                            foreach (string table in plan.RenameToLegacy)
                            {
                                schema.RenameTable(names.Target, table, names.Target, WorldAdoption.LegacyPrefix + table);
                                Log.Info($"Renamed the empty character table {names.Target}.{table} to {WorldAdoption.LegacyPrefix}{table}.");
                            }
                            foreach (string table in plan.KeptNotEmpty)
                                Log.Warn($"{names.Target}.{table} is a character table but holds {schema.Rows(names.Target, table)} row(s): "
                                    + "kept as it is (the characters' data is in the character database).");
                            schema.InsertHistory(names.Target, names.Baseline, ProductInfo.GetVersion());
                            Log.Info($"Adopted {names.Target}: {names.Baseline} recorded as applied.");
                            MigrateUnlocked(CreateContext, "world");
                            ImportMoved(schema, names);
                            return;

                        case AdoptionCase.FreshThenImport:
                            MigrateUnlocked(CreateContext, "world");
                            var source = plan.ImportTables.ToDictionary(t => t, t => schema.Rows(names.Character, WorldAdoption.LegacyPrefix + t));
                            Dictionary<string, long> copied = schema.Import(names.Character, names.Target, plan.ImportTables,
                                WorldAdoption.ImportMarker(names.Baseline), ProductInfo.GetVersion());
                            foreach (string table in plan.ImportTables)
                                Log.Info($"Imported {names.Character}.{WorldAdoption.LegacyPrefix}{table} into {names.Target}.{table}: "
                                    + $"{source[table]} row(s) there, {copied[table]} copied.");
                            ImportMoved(schema, names);
                            return;
                    }
                }
                throw new InvalidOperationException($"World database {names.Target}: the adoption did not settle (moved, then still not adoptable).");
            }
        }

        /// <summary>
        /// The one-time copy of the moved tables' rows for the importing world (<see cref="WorldAdoption.MovedImports"/>),
        /// after the world migrations: each table in its own transaction with its marker.
        /// </summary>
        private void ImportMoved(MySqlWorldSchema schema, AdoptionNames names)
        {
            MovedImportPlan plan = WorldAdoption.MovedImports(schema, names);
            foreach (string table in plan.Copy)
            {
                long rows = schema.Rows(names.Character, WorldAdoption.LegacyPrefix + table);
                Dictionary<string, long> copied = schema.Import(names.Character, names.Target, [table],
                    WorldAdoption.MovedMarker(names.Baseline, table), ProductInfo.GetVersion());
                Log.Info($"Imported {names.Character}.{WorldAdoption.LegacyPrefix}{table} into {names.Target}.{table}: {rows} row(s) there, {copied[table]} copied.");
            }
            foreach (string table in plan.MarkOnly)
            {
                schema.InsertHistory(names.Target, WorldAdoption.MovedMarker(names.Baseline, table), ProductInfo.GetVersion());
                Log.Info($"{names.Target}.{table} already holds rows (copied with the other world tables): marked as imported.");
            }
        }

        /// <summary>The names <see cref="WorldAdoption.Decide"/> works with, for this world's connection.</summary>
        private AdoptionNames Names(string connectionString)
        {
            using WorldContext world = CreateContext();
            using DbContext character = legacy.CreateOnWorldConnection();
            string characterConnection = config.GetConnectionString(DatabaseType.Character)?.ConnectionString;
            return new AdoptionNames
            {
                Target = new MySqlConnectionStringBuilder(connectionString).Database,
                Character = string.IsNullOrWhiteSpace(characterConnection) ? null : new MySqlConnectionStringBuilder(characterConnection).Database,
                LegacyWorld = options.LegacyWorldDatabase,
                ImportsLegacy = options.ImportsLegacy,
                WorldTables = TablesOf(world),
                CharacterTables = TablesOf(character),
                LegacyChain = LegacyChain(character.Database.GetMigrations()),
                Baseline = world.Database.GetMigrations().First(),
                WorldMigrations = world.Database.GetMigrations().ToList(),
                MovedTables = MovedFromCharacter,
            };
        }

        private static List<string> TablesOf(DbContext context)
            => context.Model.GetEntityTypes().Select(e => e.GetTableName()).Where(t => t != null).Distinct().ToList();

        /// <summary>
        /// Case A, first step: the pending part of <see cref="LegacyChain"/> with the character context on the world
        /// connection (a pre-split world database that is behind gets the character migrations it missed, up to
        /// <see cref="LastLegacyCharacterMigration"/> and never further).
        /// </summary>
        private void MigrateLegacyChain()
        {
            using DbContext context = legacy.CreateOnWorldConnection();
            List<string> all = context.Database.GetMigrations().ToList();
            List<string> chain = LegacyChain(all);
            var applied = context.Database.GetAppliedMigrations().ToHashSet(StringComparer.Ordinal);
            List<string> later = all.Skip(chain.Count).Where(applied.Contains).ToList();
            if (later.Count > 0)
                throw new InvalidOperationException($"The world database has character migrations after {LastLegacyCharacterMigration} "
                    + $"({string.Join(", ", later)}): a world database never gets them; check that Database:World does not name the character database.");
            List<string> pending = chain.Where(m => !applied.Contains(m)).ToList();
            if (pending.Count == 0)
                return;
            Log.Info($"Applying {pending.Count} world database migration(s)...");
            foreach (string migration in pending)
                Log.Info(migration);
            context.GetService<IMigrator>().Migrate(LastLegacyCharacterMigration);
        }

        /// <summary>
        /// True when this world server was given a world database of its own (Database:World, or its old name
        /// Database:Zone), apart from the shared character database: several worlds may then share the characters, as on
        /// live Landmark (one character travels to every server; each server has its own sites), so world-numbered ids
        /// (item guids, guild ids) come from this world's own range. False for a world database derived from the
        /// character database (<see cref="DatabaseConfig.WorldDerived"/>: a single-world install), which numbers ids as
        /// such installs always did.
        /// </summary>
        public bool SeparateWorld => HasWorldConnection && config is not DatabaseConfig { WorldDerived: true };

        /// <summary>True when a world connection string is set (configured or derived).</summary>
        private bool HasWorldConnection => !string.IsNullOrWhiteSpace(config.GetConnectionString(DatabaseType.World)?.ConnectionString);

        /// <summary>The connection the world tables are on: the world database; the character database's only where no
        /// world connection exists (a test stand-in), which <see cref="Migrate"/> refuses.</summary>
        private DatabaseType WorldType => HasWorldConnection ? DatabaseType.World : DatabaseType.Character;

        protected override WorldContext CreateContext() => new WorldContext(config, WorldType);

        /// <summary>The error line of a failed save: the text world saves always logged (they ran through the character
        /// database's save before the split).</summary>
        protected override string SaveFailedLog => "Character save failed.";

        /// <summary>
        /// This world's definition tables (definition_kind, definition, definition_history), which the definition store
        /// reads with <c>Definitions:Source = Database</c> (LandmarkEmulator.Definitions; docs/refactor-plan.md, "Static
        /// data").
        /// </summary>
        public IDefinitionRepository Definitions => definitions ??= new WorldDefinitionRepository(NewContext,
            $"world database {new MySqlConnectionStringBuilder(config.GetConnectionString(WorldType)?.ConnectionString ?? "").Database}");

        private IDefinitionRepository definitions;

        /// <summary>Every build site of this world (read-only).</summary>
        public List<ClaimModel> GetClaims()
        {
            using var context = NewContext();
            return context.Claim.AsNoTracking().ToList();
        }

        /// <summary>Every Special Access row of this world's build sites (read-only).</summary>
        public List<ClaimPermissionModel> GetClaimPermissions()
        {
            using var context = NewContext();
            return context.ClaimPermission.AsNoTracking().ToList();
        }

        /// <summary>Every placed prop of this world (read-only).</summary>
        public List<WorldPropModel> GetWorldProps()
        {
            using var context = NewContext();
            return context.WorldProp.AsNoTracking().ToList();
        }

        /// <summary>Every item in this world's chests (read-only).</summary>
        public List<ChestItemModel> GetChestItems()
        {
            using var context = NewContext();
            return context.ChestItem.AsNoTracking().ToList();
        }

        /// <summary>
        /// The highest item guid in use in [<paramref name="low"/>, <paramref name="high"/>) in this world's data: chest
        /// items and build site vendor listings (vendor listings use item guids too). 0 when there is none. The bags are
        /// in the character database (<c>CharacterDatabase.MaxItemGuid</c>).
        /// </summary>
        public ulong MaxItemGuid(ulong low = 0, ulong high = ulong.MaxValue)
        {
            using var world = NewContext();
            ulong chests = world.ChestItem.Where(r => r.Id >= low && r.Id < high).Select(r => r.Id).DefaultIfEmpty().Max();
            ulong vendor = world.ClaimVendorItem.Where(r => r.Id >= low && r.Id < high).Select(r => r.Id).DefaultIfEmpty().Max();
            return Math.Max(chests, vendor);
        }
    }
}
