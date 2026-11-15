// The world server's three databases behind one name (docs/refactor-plan.md, "Database split").
using LandmarkEmulator.Database.Auth;
using LandmarkEmulator.Database.Character;
using LandmarkEmulator.Database.World.Legacy;

// In the root namespace on purpose: a namespace LandmarkEmulator.WorldServer.Database would hide LandmarkEmulator.Database
// from the code that names Database.Auth... or Database.Character... relative to it.
namespace LandmarkEmulator.WorldServer
{
    /// <summary>
    /// The world server's databases: <see cref="Auth"/> (lmemu_auth: accounts, the server list), <see cref="Characters"/>
    /// (lmemu_character: characters and everything that travels with them, shared by every world of the realm) and
    /// <see cref="World"/> (this world's own data: build sites, props, chests, vendors, prop links, Area Tool volumes,
    /// placed designs). World tables are reached only through <see cref="World"/> and character tables only through
    /// <see cref="Characters"/>. The auth and character databases are <c>DatabaseManager</c>'s (the other servers use
    /// it directly); the world database exists in the world server only.
    /// </summary>
    public static partial class Db
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>lmemu_auth.</summary>
        public static AuthDatabase Auth => DatabaseManager.Instance.AuthDatabase;

        /// <summary>lmemu_character.</summary>
        public static CharacterDatabase Characters => DatabaseManager.Instance.CharacterDatabase;

        /// <summary>This world's own data (null until <see cref="Initialise"/> when no database is configured).</summary>
        public static WorldDatabase World { get; private set; }

        /// <summary>
        /// Opens the three databases from the world server's configuration. <paramref name="worldId"/> (ZoneServerId) names
        /// the world database when none is configured (lmemu_world_&lt;id&gt;) and picks the world that imports a bare
        /// install's world rows at its first start (world 1; WorldAdoption case C).
        /// </summary>
        public static void Initialise(DatabaseConfig config, ulong worldId)
        {
            DatabaseManager.Instance.Initialise(config);
            // Database:World as set, its old name Database:Zone, or derived from Database:Character (lmemu_world_<id>).
            if (config.ResolveWorld(worldId) is string note)
                log.Info(note);
            if (config.World != null)
                World = new WorldDatabase(config, new LegacyCharacterChain(config), new WorldAdoptionOptions
                {
                    LegacyWorldDatabase = string.IsNullOrWhiteSpace(config.LegacyWorld) ? null : config.LegacyWorld.Trim(),
                    ImportsLegacy = worldId == 1,
                });
        }

        /// <summary>
        /// Applies the world database's pending migrations (after the auth and character ones: the order is auth, then
        /// character, then world). A failure is logged as fatal and rethrown, as <c>DatabaseManager.Migrate</c> does.
        /// </summary>
        public static void MigrateWorld()
        {
            try
            {
                World?.Migrate();
            }
            catch (Exception exception)
            {
                log.Fatal(exception);
                throw;
            }
        }
    }
}
