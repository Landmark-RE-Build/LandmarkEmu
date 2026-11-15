using LandmarkEmulator.Database.World.Legacy;
using static LandmarkEmulator.Tests.Config.ConfigSources;

namespace LandmarkEmulator.Tests.Config
{
    /// <summary>
    /// The world database's configuration after the database split (docs/refactor-plan.md, "Database split", DB8):
    /// Database:World, its old name Database:Zone, the default derived from the character database
    /// (lmemu_world_&lt;ZoneServerId&gt;), Database:LegacyWorld for the one-time move of a pre-split database, and the world
    /// compose file that sets them.
    /// </summary>
    public class DatabaseConfigTests
    {
        private const string CharacterConnection = "server=db;port=3306;user=u;password=p;database=lmemu_character";

        private static DatabaseConnectionString Connection(string database)
            => new() { Provider = DatabaseProvider.MySql, ConnectionString = $"server=db;port=3306;user=u;password=p;database={database}" };

        private static string DatabaseOf(IDatabaseConfig config, DatabaseType type)
            => DatabaseConfig.DatabaseOf(config.GetConnectionString(type)?.ConnectionString);

        [Fact]
        public void World_AsSet_IsUsed()
        {
            var config = new DatabaseConfig { Character = Connection("lmemu_character"), World = Connection("lmemu_world_7"), Zone = Connection("old") };
            Assert.Null(config.ResolveWorld(3), "nothing to log when Database:World is set");
            Assert.Equal("lmemu_world_7", DatabaseOf(config, DatabaseType.World));
            Assert.False(config.WorldDerived, "set, not derived");
            Assert.True(new WorldDatabase(config).SeparateWorld, "a configured world database keeps its own id ranges");
        }

        [Fact]
        public void Zone_IsTheOldNameOfWorld()
        {
            var config = new DatabaseConfig { Character = Connection("lmemu_character"), Zone = Connection("lmemu_world_dev") };
            Assert.Equal("lmemu_world_dev", DatabaseOf(config, DatabaseType.World), "read as World before the start resolves it");
            Assert.Equal(DatabaseType.World, DatabaseType.Zone);
            string note = config.ResolveWorld(1);
            Assert.True(note != null && note.Contains("Database:Zone") && note.Contains("lmemu_world_dev"), "logged as the old name: " + note);
            Assert.Same(config.Zone, config.World);
            Assert.False(config.WorldDerived);
            Assert.True(new WorldDatabase(config).SeparateWorld);
        }

        [Fact]
        public void Unset_IsDerivedFromTheCharacterDatabase()
        {
            var config = new DatabaseConfig { Character = new DatabaseConnectionString { Provider = DatabaseProvider.MySql, ConnectionString = CharacterConnection } };
            string note = config.ResolveWorld(93);
            Assert.True(note != null && note.Contains("lmemu_world_93"), "logged: " + note);
            Assert.Equal("lmemu_world_93", DatabaseOf(config, DatabaseType.World));
            var derived = new MySqlConnector.MySqlConnectionStringBuilder(config.World.ConnectionString);
            var character = new MySqlConnector.MySqlConnectionStringBuilder(CharacterConnection);
            Assert.Equal((character.Server, character.Port, character.UserID, character.Password), (derived.Server, derived.Port, derived.UserID, derived.Password),
                "same server and credentials as the character database");
            Assert.Equal(DatabaseProvider.MySql, config.World.Provider);
            Assert.True(config.WorldDerived);
            Assert.False(new WorldDatabase(config).SeparateWorld, "a derived world database (one world) numbers ids as single-world installs did");
            Assert.Equal("lmemu_world_1", DatabaseConfig.WorldDatabaseName(1));
        }

        [Fact]
        public void Nothing_Set_StaysUnset()
        {
            var config = new DatabaseConfig();
            Assert.Null(config.ResolveWorld(1));
            Assert.Null(config.GetConnectionString(DatabaseType.World));
            Assert.False(config.WorldDerived);
        }

        [Fact]
        public void Configuration_BindsWorld_Zone_AndLegacyWorld()
        {
            IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Database:World:ConnectionString"] = "server=db;database=lmemu_world_2",
                ["Database:Zone:ConnectionString"] = "server=db;database=lmemu_world_old",
                ["Database:LegacyWorld"] = "lmemu_world_liberation",
                ["Database:WorldDerived"] = "true",
            }).Build();
            DatabaseConfig config = configuration.GetSection("Database").Get<DatabaseConfig>();
            Assert.Equal("lmemu_world_2", DatabaseOf(config, DatabaseType.World), "World wins over Zone");
            Assert.Equal("lmemu_world_liberation", config.LegacyWorld);
            Assert.False(config.WorldDerived, "WorldDerived is never read from a settings file");
        }

        /// <summary>
        /// The world compose file names the world database by id and the pre-split one by key: Database__World__* with
        /// lmemu_world_${WORLD_ID:-1}, Database__LegacyWorld with ${LEGACY_WORLD_DB:-lmemu_world_${WORLD_KEY:-main}}, and no
        /// Database__Zone__* any more (the code still reads it, for older override files).
        /// </summary>
        [Fact]
        public void WorldCompose_SetsTheWorldDatabaseById()
        {
            Assert.Contains("Database__World__ConnectionString", Compose.Keys);
            Assert.Contains("database=lmemu_world_${WORLD_ID:-1}", Compose["Database__World__ConnectionString"].Raw);
            Assert.Equal("MySql", Compose["Database__World__Provider"].Raw);
            Assert.Equal("${LEGACY_WORLD_DB:-lmemu_world_${WORLD_KEY:-main}}", Compose["Database__LegacyWorld"].Raw);
            Assert.Empty(Compose.Keys.Where(k => k.StartsWith("Database__Zone", StringComparison.Ordinal)), "old Database__Zone keys in the world compose");
            Assert.True(EnvExample.ContainsKey("LEGACY_WORLD_DB"), "LEGACY_WORLD_DB is documented in .env.example");
            Assert.True(EnvExample.ContainsKey("WORLD_ID") && EnvExample.ContainsKey("WORLD_KEY"));
        }

        /// <summary>The options the world server's start gives the adoption: the legacy database from Database:LegacyWorld,
        /// the import by world 1 only (WorldAdoption case C).</summary>
        [Fact]
        public void AdoptionOptions_Default()
        {
            var options = new WorldAdoptionOptions();
            Assert.Null(options.LegacyWorldDatabase);
            Assert.False(options.ImportsLegacy);
        }
    }
}
