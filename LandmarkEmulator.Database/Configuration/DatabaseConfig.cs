using MySqlConnector;

namespace LandmarkEmulator.Database.Configuration
{
    public class DatabaseConfig : IDatabaseConfig
    {
        public DatabaseConnectionString Auth { get; set; }
        public DatabaseConnectionString Character { get; set; }
        /// <summary>
        /// This world server's own database (Database:World / Database__World__ConnectionString), lmemu_world_&lt;id&gt;.
        /// When neither it nor <see cref="Zone"/> is set, <see cref="ResolveWorld"/> derives it from
        /// <see cref="Character"/> (the same server, database lmemu_world_&lt;ZoneServerId&gt;).
        /// </summary>
        public DatabaseConnectionString World { get; set; }
        /// <summary>The old name of <see cref="World"/> (Database:Zone): read as <see cref="World"/> when that is not set.</summary>
        public DatabaseConnectionString Zone { get; set; }
        /// <summary>The social service's own database, lmemu_social (LandmarkEmulator.SocialServer only).</summary>
        public DatabaseConnectionString Social { get; set; }

        /// <summary>
        /// The pre-split world database this world's database replaces (Database:LegacyWorld; Docker sets
        /// lmemu_world_&lt;WORLD_KEY&gt;, overridable with LEGACY_WORLD_DB): when this world's database is missing or empty
        /// at start, its tables are moved over once (WorldAdoption, case B). Empty: none.
        /// </summary>
        public string LegacyWorld { get; set; }

        /// <summary>True when <see cref="ResolveWorld"/> derived the world database from the character one (no
        /// Database:World or Database:Zone was set).</summary>
        public bool WorldDerived { get; private set; }

        public IConnectionString GetConnectionString(DatabaseType type)
        {
            return type switch
            {
                DatabaseType.Auth => Auth,
                DatabaseType.Character => Character,
                DatabaseType.World => World ?? Zone,
                DatabaseType.Social => Social,
                _ => throw new ArgumentException($"Invalid database type: {type:G}", nameof(type))
            };
        }

        /// <summary>The database a connection string names (null when the string is empty).</summary>
        public static string DatabaseOf(string connectionString)
            => string.IsNullOrWhiteSpace(connectionString) ? null : new MySqlConnectionStringBuilder(connectionString).Database;

        /// <summary>The world database's name for a world id: lmemu_world_&lt;id&gt;.</summary>
        public static string WorldDatabaseName(ulong worldId) => $"lmemu_world_{worldId}";

        /// <summary>
        /// Settles <see cref="World"/> for the world server <paramref name="worldId"/> (ZoneServerId), once at start:
        /// Database:World as set; else Database:Zone (its old name), taken over as <see cref="World"/>; else, when the
        /// character database is set, derived from it (same server and credentials, database lmemu_world_&lt;id&gt;,
        /// <see cref="WorldDerived"/>). Returns the line to log (null when Database:World was set), or null with nothing
        /// set at all.
        /// </summary>
        public string ResolveWorld(ulong worldId)
        {
            if (!string.IsNullOrWhiteSpace(World?.ConnectionString))
                return null;
            if (!string.IsNullOrWhiteSpace(Zone?.ConnectionString))
            {
                World = Zone;
                return $"Database:Zone (Database__Zone__ConnectionString) is the old name of Database:World; read as the world "
                    + $"database {DatabaseOf(World.ConnectionString)}. Rename it to Database:World.";
            }
            if (string.IsNullOrWhiteSpace(Character?.ConnectionString))
                return null;
            var builder = new MySqlConnectionStringBuilder(Character.ConnectionString) { Database = WorldDatabaseName(worldId) };
            World = new DatabaseConnectionString { Provider = Character.Provider, ConnectionString = builder.ConnectionString };
            WorldDerived = true;
            return $"No Database:World set: this world keeps its data in {builder.Database} on the character database's server.";
        }
    }
}
