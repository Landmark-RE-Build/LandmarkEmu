// The server-wide lock around one database's migrations (docs/refactor-plan.md, "Database split").
using MySqlConnector;
using NLog;

namespace LandmarkEmulator.Database
{
    /// <summary>
    /// A named MariaDB / MySQL user lock (<c>GET_LOCK('lmemu_migrate:&lt;database&gt;', 300)</c>) held while one
    /// database's migrations run, so two servers that migrate the same database at the same moment (the auth server and
    /// a world server both apply the auth and character migrations at start) take turns instead of racing: the second one
    /// waits, then finds nothing pending.
    ///
    /// <para>The lock lives on a connection of its own, opened without a database (the database may not exist yet:
    /// <c>Database.Migrate()</c> creates it) and without pooling, so closing it really ends the session. A user lock is
    /// server-wide, so the name carries the database name. EF Core's own migration lock (Pomelo takes one inside
    /// <c>Migrate()</c>) is separate and unchanged; this one also covers the work around <c>Migrate()</c> (the pending
    /// list and its log lines, and later the world database adoption).</para>
    /// </summary>
    public static class MigrationLock
    {
        /// <summary>How long a server waits for another one's migrations before it gives up (seconds).</summary>
        public const int TimeoutSeconds = 300;

        /// <summary>The lock name prefix; the database name follows.</summary>
        public const string Prefix = "lmemu_migrate:";

        /// <summary>MariaDB and MySQL refuse user lock names longer than this.</summary>
        private const int MaxNameLength = 64;

        /// <summary>The lock name of one database (cut to the server's limit; two long names that share their first 64
        /// characters only wait for each other, which is safe).</summary>
        public static string NameOf(string database)
        {
            string name = Prefix + database;
            return name.Length <= MaxNameLength ? name : name[..MaxNameLength];
        }

        /// <summary>
        /// Takes the migration lock of the database <paramref name="connectionString"/> names and returns the scope that
        /// releases it. Waits up to <see cref="TimeoutSeconds"/> (logged once when another server holds it); throws
        /// <see cref="TimeoutException"/> when the wait runs out and <see cref="InvalidOperationException"/> when the
        /// server reports an error.
        /// </summary>
        public static IDisposable Acquire(string connectionString, ILogger log)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            string database = builder.Database;
            string name = NameOf(database);
            builder.Database = "";
            builder.Pooling = false;

            var connection = new MySqlConnection(builder.ConnectionString);
            try
            {
                connection.Open();
                if (GetLock(connection, name, 0) != 1)
                {
                    log.Info($"Waiting for another server's migrations of {database} (lock {name}, up to {TimeoutSeconds} s)...");
                    long? got = GetLock(connection, name, TimeoutSeconds);
                    if (got == 0)
                        throw new TimeoutException($"The migration lock {name} of database {database} was not free after "
                            + $"{TimeoutSeconds} s: another server is still migrating it (or hangs). Start again when it is done.");
                    if (got != 1)
                        throw new InvalidOperationException($"GET_LOCK('{name}') failed on the database server (result NULL).");
                }
                return new Scope(connection, name, log);
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        /// <summary><c>SELECT GET_LOCK(name, timeout)</c>: 1 got it, 0 timed out, null an error.</summary>
        private static long? GetLock(MySqlConnection connection, string name, int timeoutSeconds)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT GET_LOCK(@name, @timeout)";
            command.CommandTimeout = timeoutSeconds + 30;
            command.Parameters.AddWithValue("@name", name);
            command.Parameters.AddWithValue("@timeout", timeoutSeconds);
            object result = command.ExecuteScalar();
            return result is null or DBNull ? null : Convert.ToInt64(result);
        }

        private sealed class Scope : IDisposable
        {
            private MySqlConnection connection;
            private readonly string name;
            private readonly ILogger log;

            public Scope(MySqlConnection connection, string name, ILogger log)
            {
                this.connection = connection;
                this.name = name;
                this.log = log;
            }

            /// <summary>Releases the lock (closing the session would release it too, so a failed release is only logged).</summary>
            public void Dispose()
            {
                if (connection == null)
                    return;
                try
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = "SELECT RELEASE_LOCK(@name)";
                    command.Parameters.AddWithValue("@name", name);
                    command.ExecuteScalar();
                }
                catch (Exception e)
                {
                    log.Warn($"Releasing the migration lock {name} failed ({e.Message}); closing its connection releases it.");
                }
                finally
                {
                    connection.Dispose();
                    connection = null;
                }
            }
        }
    }
}
