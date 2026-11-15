// Adopting a world database made before the database split (docs/refactor-plan.md, "Database split", step DB7).

namespace LandmarkEmulator.Database.World.Legacy
{
    /// <summary>What <see cref="WorldAdoption.Decide"/> found the world database to be, and so what happens at start.</summary>
    public enum AdoptionCase
    {
        /// <summary>Already a world database (its history has the world baseline): only the world migrations run.</summary>
        UpToDate,
        /// <summary>No world database yet and nothing to bring over: the world migrations create it.</summary>
        Fresh,
        /// <summary>
        /// Case A: a pre-split world database (its history has the character context's migrations; dev, LandmarkLocal and
        /// every Docker world before the split). The character chain is brought to its last legacy migration, the
        /// character-only tables it holds (empty there) are renamed to <c>legacy_*</c>, the baseline's history row is
        /// written, then the world migrations run.
        /// </summary>
        AdoptInPlace,
        /// <summary>
        /// Case B: the world database is missing or empty, and the pre-split world database it replaces (named by key,
        /// <c>lmemu_world_&lt;WORLD_KEY&gt;</c>) exists: its tables are moved over (<c>RENAME TABLE old.t TO new.t</c>,
        /// same server, atomic per table), then it is adopted as in case A.
        /// </summary>
        MoveThenAdopt,
        /// <summary>
        /// Case C: the world database is new (or holds only the baseline, with empty world tables), this world is the one
        /// that imports, and the character database's <c>legacy_*</c> world tables (a bare install kept its world data
        /// there before the split) have rows: the world migrations create the tables, then the rows are copied in one
        /// transaction.
        /// </summary>
        FreshThenImport,
    }

    /// <summary>The decision and the table lists that go with it (empty where the case needs none).</summary>
    public sealed record AdoptionPlan(AdoptionCase Case, string Reason)
    {
        /// <summary>Case B: the database the tables move from, and the tables.</summary>
        public string MoveFrom { get; init; }
        public IReadOnlyList<string> TablesToMove { get; init; } = [];
        /// <summary>Case A: the character-only tables of the world database that are empty and become <c>legacy_*</c>.</summary>
        public IReadOnlyList<string> RenameToLegacy { get; init; } = [];
        /// <summary>Case A: character-only tables that hold rows: logged and kept as they are.</summary>
        public IReadOnlyList<string> KeptNotEmpty { get; init; } = [];
        /// <summary>Case C: the world tables whose <c>legacy_*</c> copy in the character database has rows.</summary>
        public IReadOnlyList<string> ImportTables { get; init; } = [];
    }

    /// <summary>
    /// What the adoption reads from the database server (information_schema and the migration history); a fake one
    /// serves the offline decision-table test.
    /// </summary>
    public interface IWorldSchema
    {
        bool DatabaseExists(string database);
        /// <summary>The base tables of a database (empty when it does not exist).</summary>
        IReadOnlySet<string> Tables(string database);
        /// <summary>The migration ids in its <c>__EFMigrationsHistory</c> (empty when there is none).</summary>
        IReadOnlySet<string> History(string database);
        /// <summary>The exact row count of a table that exists.</summary>
        long Rows(string database, string table);
    }

    /// <summary>The names the decision works with.</summary>
    public sealed record AdoptionNames
    {
        /// <summary>This world's database.</summary>
        public string Target { get; init; }
        /// <summary>The shared character database.</summary>
        public string Character { get; init; }
        /// <summary>The pre-split world database this one replaces (case B), or null.</summary>
        public string LegacyWorld { get; init; }
        /// <summary>True for the world that imports a bare install's world rows (case C).</summary>
        public bool ImportsLegacy { get; init; }
        /// <summary>The world tables (WorldContext's).</summary>
        public IReadOnlyList<string> WorldTables { get; init; } = [];
        /// <summary>The character-only tables (CharacterContext's after the split).</summary>
        public IReadOnlyList<string> CharacterTables { get; init; } = [];
        /// <summary>The character context's migrations a pre-split world database got (WorldDatabase.LegacyChain).</summary>
        public IReadOnlyList<string> LegacyChain { get; init; } = [];
        /// <summary>The world baseline migration id.</summary>
        public string Baseline { get; init; }
        /// <summary>Every world migration id of this code (WorldContext's, the baseline first); empty: the baseline only.</summary>
        public IReadOnlyList<string> WorldMigrations { get; init; } = [];
        /// <summary>
        /// The tables a world migration after the baseline took over from the character context
        /// (<c>WorldDatabase.MovedFromCharacter</c>): the character chain made an empty copy of each in every pre-split
        /// world database (their rows were always in the character database, renamed there to <c>legacy_*</c> by the
        /// character migration that gave them up).
        /// </summary>
        public IReadOnlyList<string> MovedTables { get; init; } = [];
    }

    /// <summary>What <see cref="WorldAdoption.MovedImports"/> found: the moved tables to copy now, and those only to mark.</summary>
    public sealed record MovedImportPlan
    {
        /// <summary>Copy <c>character.legacy_&lt;t&gt;</c> into <c>world.&lt;t&gt;</c>, then write the table's marker.</summary>
        public IReadOnlyList<string> Copy { get; init; } = [];
        /// <summary>The world table holds rows already (case C copied them): only write the marker.</summary>
        public IReadOnlyList<string> MarkOnly { get; init; } = [];
    }

    /// <summary>
    /// Decides how a world database is adopted at start (cases A, B, C above), from what <see cref="IWorldSchema"/>
    /// reads. Pure: the world database runs the plan under its migration lock (<c>WorldDatabase.Migrate</c>). Nothing is
    /// ever dropped: tables are renamed or copied. Any shape it does not recognise stops the start with the reason
    /// (<see cref="InvalidOperationException"/>) instead of guessing.
    /// </summary>
    public static class WorldAdoption
    {
        /// <summary>The migration history table of both contexts.</summary>
        public const string HistoryTable = "__EFMigrationsHistory";

        /// <summary>The prefix renamed tables get (in the world database for case A, in the character database by the
        /// character migration SplitWorldTables).</summary>
        public const string LegacyPrefix = "legacy_";

        /// <summary>The history row written once case C's copy committed, so it never runs twice.</summary>
        public static string ImportMarker(string baseline) => baseline + "_LegacyImport";

        /// <summary>The history row written once a moved table's rows were copied (<see cref="MovedImports"/>).</summary>
        public static string MovedMarker(string baseline, string table) => baseline + "_LegacyImport_" + table;

        /// <summary>
        /// The one-time copy of the moved tables (<see cref="AdoptionNames.MovedTables"/>) for the world that imports a
        /// pre-split install's world rows, run after the world migrations on every start: a moved table whose
        /// <c>legacy_*</c> copy in the character database has rows and whose marker is not in the world history is copied
        /// when the world table is empty, else only marked (case C already copied it with the other world tables).
        /// Every other world, and a table without legacy rows, gets nothing: the copy is idempotent.
        /// </summary>
        public static MovedImportPlan MovedImports(IWorldSchema schema, AdoptionNames names)
        {
            if (!names.ImportsLegacy || string.IsNullOrEmpty(names.Character) || !schema.DatabaseExists(names.Character)
                || !schema.DatabaseExists(names.Target) || names.MovedTables.Count == 0)
                return new MovedImportPlan();
            IReadOnlySet<string> characterTables = schema.Tables(names.Character);
            IReadOnlySet<string> tables = schema.Tables(names.Target);
            IReadOnlySet<string> history = tables.Contains(HistoryTable) ? schema.History(names.Target) : new HashSet<string>();
            var copy = new List<string>();
            var markOnly = new List<string>();
            foreach (string table in names.MovedTables)
            {
                if (!tables.Contains(table) || history.Contains(MovedMarker(names.Baseline, table))
                    || !characterTables.Contains(LegacyPrefix + table) || schema.Rows(names.Character, LegacyPrefix + table) == 0)
                    continue;
                (schema.Rows(names.Target, table) == 0 ? copy : markOnly).Add(table);
            }
            return new MovedImportPlan { Copy = copy, MarkOnly = markOnly };
        }

        public static AdoptionPlan Decide(IWorldSchema schema, AdoptionNames names)
        {
            if (string.IsNullOrEmpty(names.Target))
                throw new InvalidOperationException("The world database connection string names no database.");
            if (string.Equals(names.Target, names.Character, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"The world database is the character database ({names.Target}). Since the "
                    + "database split each world keeps its data in a database of its own: set Database:World (or Database:Zone).");

            bool exists = schema.DatabaseExists(names.Target);
            IReadOnlySet<string> tables = exists ? schema.Tables(names.Target) : new HashSet<string>();
            IReadOnlySet<string> history = exists && tables.Contains(HistoryTable) ? schema.History(names.Target) : new HashSet<string>();

            bool hasBaseline = history.Contains(names.Baseline);
            bool hasLegacyHistory = names.LegacyChain.Any(history.Contains);
            bool worldTablesEmpty = names.WorldTables.All(t => !tables.Contains(t) || schema.Rows(names.Target, t) == 0);
            bool empty = tables.All(t => t == HistoryTable) && history.Count == 0;

            if (hasBaseline)
            {
                // Case C again after a start that stopped between creating the tables and the copy (the history holds
                // world migrations only: the baseline and the ones after it, which the same start applied first).
                var worldMigrations = new HashSet<string>(names.WorldMigrations, StringComparer.Ordinal) { names.Baseline };
                if (!history.Contains(ImportMarker(names.Baseline)) && history.All(worldMigrations.Contains) && worldTablesEmpty)
                {
                    AdoptionPlan import = ImportPlan(schema, names, "the world database holds only the baseline");
                    if (import != null)
                        return import;
                }
                return new AdoptionPlan(AdoptionCase.UpToDate, "the world database has the world baseline");
            }

            if (hasLegacyHistory)
            {
                var rename = new List<string>();
                var kept = new List<string>();
                // The character tables, and the moved tables' empty copies the chain made (a world migration creates them
                // anew after the baseline; their rows are the character database's).
                foreach (string table in names.CharacterTables.Concat(names.MovedTables).Where(tables.Contains).Distinct().Order(StringComparer.Ordinal))
                {
                    if (tables.Contains(LegacyPrefix + table))
                        throw new InvalidOperationException($"{names.Target} has both {table} and {LegacyPrefix}{table}: adopt it by hand.");
                    bool noRows = schema.Rows(names.Target, table) == 0;
                    if (!noRows && names.MovedTables.Contains(table))
                        throw new InvalidOperationException($"{names.Target}.{table} holds rows, but a world database never wrote that table "
                            + "before it moved there (its rows are the character database's): adopt it by hand.");
                    (noRows ? rename : kept).Add(table);
                }
                return new AdoptionPlan(AdoptionCase.AdoptInPlace, "the world database was made by the character migrations")
                {
                    RenameToLegacy = rename,
                    KeptNotEmpty = kept,
                };
            }

            if (!empty)
                throw new InvalidOperationException($"{names.Target} holds tables but no migration history EF knows "
                    + $"({string.Join(", ", tables.Order(StringComparer.Ordinal))}): it is not a world database; check Database:World.");

            if (!string.IsNullOrEmpty(names.LegacyWorld)
                && !string.Equals(names.LegacyWorld, names.Target, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(names.LegacyWorld, names.Character, StringComparison.OrdinalIgnoreCase)
                && schema.DatabaseExists(names.LegacyWorld))
            {
                IReadOnlySet<string> legacyTables = schema.Tables(names.LegacyWorld);
                IReadOnlySet<string> legacyHistory = legacyTables.Contains(HistoryTable) ? schema.History(names.LegacyWorld) : new HashSet<string>();
                if (names.LegacyChain.Any(legacyHistory.Contains))
                    return new AdoptionPlan(AdoptionCase.MoveThenAdopt, $"the pre-split world database {names.LegacyWorld} exists")
                    {
                        MoveFrom = names.LegacyWorld,
                        TablesToMove = legacyTables.Order(StringComparer.Ordinal).ToList(),
                    };
                if (legacyTables.Count > 0)
                    throw new InvalidOperationException($"{names.LegacyWorld} (the legacy world database to move) holds tables but "
                        + "no character migration history: it is not a pre-split world database; check LEGACY_WORLD_DB.");
            }

            return ImportPlan(schema, names, "the world database is new")
                ?? new AdoptionPlan(AdoptionCase.Fresh, "the world database is new and nothing is to be brought over");
        }

        /// <summary>
        /// The warning for a start that leaves <see cref="AdoptionNames.LegacyWorld"/> behind although it still holds
        /// tables: this world's database already existed (adopted, pre-split, or made by case C), and a pre-split world
        /// database is only moved (case B) into a missing or empty one. A wrong legacy name on an earlier start (case C
        /// imported stale rows instead) looks just like a good start otherwise. Null when there is nothing to warn about:
        /// no legacy name, it names this world's or the character database, it is missing or empty, or the plan moves it.
        /// Only logged; the plan is not changed.
        /// </summary>
        public static string LegacyWorldNotMoved(IWorldSchema schema, AdoptionNames names, AdoptionPlan plan)
        {
            string legacy = names.LegacyWorld;
            if (plan.Case == AdoptionCase.MoveThenAdopt || string.IsNullOrEmpty(legacy)
                || string.Equals(legacy, names.Target, StringComparison.OrdinalIgnoreCase)
                || string.Equals(legacy, names.Character, StringComparison.OrdinalIgnoreCase)
                || !schema.DatabaseExists(legacy))
                return null;
            IReadOnlySet<string> tables = schema.Tables(legacy);
            if (tables.Count == 0)
                return null;
            List<string> withRows = names.WorldTables.Where(tables.Contains)
                .Select(t => (Table: t, Rows: schema.Rows(legacy, t))).Where(t => t.Rows > 0)
                .Select(t => $"{t.Table} {t.Rows}").ToList();
            string rows = withRows.Count == 0 ? "no world table with rows" : "world rows: " + string.Join(", ", withRows);
            return $"World database {names.Target}: the legacy world database {legacy} (Database:LegacyWorld) still holds "
                + $"{tables.Count} table(s) ({rows}), and they were NOT moved: {names.Target} already exists ({plan.Case}: "
                + $"{plan.Reason}), and a pre-split world database is only moved into a missing or empty one. Check which of "
                + $"the two holds this world's build sites, props and chests. If it is {legacy}: stop the world, back up both, "
                + $"drop {names.Target} and start again, so the tables are moved. If {names.Target} is right, {legacy} is left "
                + "over: back it up, then drop it (this warning comes on every start until then).";
        }

        /// <summary>Case C when this world imports and the character database's legacy world tables have rows, else null.</summary>
        private static AdoptionPlan ImportPlan(IWorldSchema schema, AdoptionNames names, string why)
        {
            if (!names.ImportsLegacy || string.IsNullOrEmpty(names.Character) || !schema.DatabaseExists(names.Character))
                return null;
            IReadOnlySet<string> characterTables = schema.Tables(names.Character);
            List<string> import = names.WorldTables
                .Where(t => characterTables.Contains(LegacyPrefix + t) && schema.Rows(names.Character, LegacyPrefix + t) > 0)
                .ToList();
            return import.Count == 0 ? null
                : new AdoptionPlan(AdoptionCase.FreshThenImport, $"{why}; {names.Character} holds a bare install's world rows")
                {
                    ImportTables = import,
                };
        }
    }
}
