// The world database adoption's view of the database server (information_schema, migration history, row counts).
using MySqlConnector;

namespace LandmarkEmulator.Database.World.Legacy
{
    /// <summary>
    /// <see cref="IWorldSchema"/> on a MariaDB / MySQL server, and the statements the adoption runs there (renames,
    /// moves, the history row, the case C copy). One connection to the server without a default database (the world
    /// database may not exist yet); every name is quoted.
    /// </summary>
    public sealed class MySqlWorldSchema : IWorldSchema, IDisposable
    {
        private readonly MySqlConnection connection;

        /// <param name="connectionString">Any connection string of the server (its database is ignored).</param>
        public MySqlWorldSchema(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString) { Database = "", Pooling = false };
            connection = new MySqlConnection(builder.ConnectionString);
            connection.Open();
        }

        public void Dispose() => connection.Dispose();

        /// <summary>A quoted identifier (<c>`name`</c>, backticks doubled).</summary>
        public static string Quote(string name) => "`" + name.Replace("`", "``") + "`";

        private MySqlCommand Command(string sql, MySqlTransaction transaction = null)
        {
            MySqlCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = transaction;
            command.CommandTimeout = 600;
            return command;
        }

        public bool DatabaseExists(string database)
        {
            using MySqlCommand command = Command("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = @db");
            command.Parameters.AddWithValue("@db", database);
            return Convert.ToInt64(command.ExecuteScalar()) > 0;
        }

        public IReadOnlySet<string> Tables(string database)
        {
            using MySqlCommand command = Command("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA = @db AND TABLE_TYPE = 'BASE TABLE'");
            command.Parameters.AddWithValue("@db", database);
            var tables = new HashSet<string>(StringComparer.Ordinal);
            using MySqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
                tables.Add(reader.GetString(0));
            return tables;
        }

        public IReadOnlySet<string> History(string database)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            using MySqlCommand command = Command($"SELECT MigrationId FROM {Quote(database)}.{Quote(WorldAdoption.HistoryTable)}");
            using MySqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
                ids.Add(reader.GetString(0));
            return ids;
        }

        public long Rows(string database, string table)
        {
            using MySqlCommand command = Command($"SELECT COUNT(*) FROM {Quote(database)}.{Quote(table)}");
            return Convert.ToInt64(command.ExecuteScalar());
        }

        /// <summary>The columns of a table, in their order.</summary>
        public List<string> Columns(string database, string table)
        {
            using MySqlCommand command = Command("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = @db AND TABLE_NAME = @t ORDER BY ORDINAL_POSITION");
            command.Parameters.AddWithValue("@db", database);
            command.Parameters.AddWithValue("@t", table);
            var columns = new List<string>();
            using MySqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
                columns.Add(reader.GetString(0));
            return columns;
        }

        public void CreateDatabase(string database)
        {
            using MySqlCommand command = Command($"CREATE DATABASE IF NOT EXISTS {Quote(database)} CHARACTER SET utf8mb4");
            command.ExecuteNonQuery();
        }

        /// <summary><c>RENAME TABLE a.x TO b.y</c>: atomic per table, instant, also across databases of the server.</summary>
        public void RenameTable(string fromDatabase, string fromTable, string toDatabase, string toTable)
        {
            using MySqlCommand command = Command($"RENAME TABLE {Quote(fromDatabase)}.{Quote(fromTable)} TO {Quote(toDatabase)}.{Quote(toTable)}");
            command.ExecuteNonQuery();
        }

        /// <summary>Writes one history row (the migration counts as applied, its Up is not run).</summary>
        public void InsertHistory(string database, string migrationId, string productVersion, MySqlTransaction transaction = null)
        {
            using MySqlCommand command = Command($"INSERT INTO {Quote(database)}.{Quote(WorldAdoption.HistoryTable)} (MigrationId, ProductVersion) VALUES (@id, @version)", transaction);
            command.Parameters.AddWithValue("@id", migrationId);
            command.Parameters.AddWithValue("@version", productVersion);
            command.ExecuteNonQuery();
        }

        /// <summary>
        /// Case C: copies every <paramref name="tables"/> row from <c>source.legacy_&lt;t&gt;</c> into <c>target.&lt;t&gt;</c>
        /// (by column name: the target's columns, all of which the source must have) and writes the import marker, in one
        /// transaction. Returns the copied row count per table.
        /// </summary>
        public Dictionary<string, long> Import(string source, string target, IReadOnlyList<string> tables, string marker, string productVersion)
        {
            var copied = new Dictionary<string, long>(StringComparer.Ordinal);
            var columnsOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string table in tables)
            {
                List<string> columns = Columns(target, table);
                var available = new HashSet<string>(Columns(source, WorldAdoption.LegacyPrefix + table), StringComparer.OrdinalIgnoreCase);
                List<string> missing = columns.FindAll(c => !available.Contains(c));
                if (missing.Count > 0)
                    throw new InvalidOperationException($"{source}.{WorldAdoption.LegacyPrefix}{table} lacks the column(s) "
                        + $"{string.Join(", ", missing)} of {target}.{table}: it is not the pre-split table; copy it by hand.");
                columnsOf[table] = columns;
            }
            using MySqlTransaction transaction = connection.BeginTransaction();
            foreach (string table in tables)
            {
                string list = string.Join(", ", columnsOf[table].ConvertAll(Quote));
                using MySqlCommand command = Command($"INSERT INTO {Quote(target)}.{Quote(table)} ({list}) SELECT {list} FROM "
                    + $"{Quote(source)}.{Quote(WorldAdoption.LegacyPrefix + table)}", transaction);
                copied[table] = command.ExecuteNonQuery();
            }
            InsertHistory(target, marker, productVersion, transaction);
            transaction.Commit();
            return copied;
        }
    }
}
