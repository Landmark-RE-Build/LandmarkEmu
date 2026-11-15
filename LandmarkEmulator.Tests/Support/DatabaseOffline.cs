using LandmarkEmulator.Database;
using LandmarkEmulator.Database.Auth;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Builds the server's EF Core contexts (auth, character, the character context on a world connection, social,
    /// world)
    /// <b>without a database</b>, for the offline database tests (<c>Tests/Database/ModelTests.cs</c>).
    ///
    /// <para><b>Why this helper exists.</b> The contexts are made the way the servers make them:
    /// <c>new XContext(IDatabaseConfig)</c>, whose <c>OnConfiguring</c> calls <see cref="Extensions.UseConfiguration"/>.
    /// That method asks the database server for its version (<c>ServerVersion.AutoDetect</c>, which opens a connection)
    /// the first time it sees a connection string, and keeps the answer in a private per-connection-string cache. The
    /// tests must not open a connection, and Part 1 of the rework may not add a product seam for this, so the helper
    /// puts a fixed version into that cache for one connection string that names no server
    /// (<see cref="ConnectionString"/>). From then on <c>UseConfiguration</c> runs exactly as in production (MySQL
    /// provider through Pomelo, the same retry options, the same <c>OnConfiguring</c> extras such as the auth
    /// context's sensitive-data logging) and only skips the version question. Nothing in the tests below connects:
    /// building the model, <c>HasPendingModelChanges()</c>, <c>GenerateCreateScript()</c> and <c>GetMigrations()</c>
    /// all work on the compiled model, the migrations and the model snapshot in the assemblies.</para>
    ///
    /// <para><b>The fixed version.</b> <see cref="Version"/> is MariaDB 11.4, the version the Docker stack runs
    /// (<c>mariadb:11.4</c>) and the one the social design-time factory already fixes. The version influences the
    /// generated SQL (which features Pomelo may use), so the DDL goldens are "the DDL for MariaDB 11.4".</para>
    ///
    /// <para>The cache field is found by reflection by its name; if a later step renames or removes it,
    /// <see cref="PinServerVersion"/> fails with a message that says so, instead of the tests silently trying to
    /// connect.</para>
    /// </summary>
    public static class DatabaseOffline
    {
        /// <summary>The server version every offline context is built for: MariaDB 11.4 (the Docker stack's image).</summary>
        public static readonly ServerVersion Version = new MariaDbServerVersion(new Version(11, 4));

        /// <summary>A MySQL connection string that names no reachable server. It is only ever parsed, never opened; the
        /// database name is a reminder for anyone who sees it in a log.</summary>
        public const string ConnectionString = "server=offline.invalid;database=lmemu_offline_model_tests";

        /// <summary>Name of the private per-connection-string version cache in <see cref="Extensions"/>.</summary>
        private const string VersionCacheField = "serverVersions";

        private static readonly object pinLock = new();
        private static bool pinned;

        /// <summary>The contexts the tests cover, by the folder name their goldens use
        /// (<c>Golden/Database/&lt;name&gt;/</c>).</summary>
        public static readonly string[] ContextNames = ["Auth", "Character", "Social", "World"];

        /// <summary>
        /// A new context of the named kind (<see cref="ContextNames"/>), built through the production constructor and
        /// <c>OnConfiguring</c>, on <see cref="ConnectionString"/>. The caller disposes it.
        /// </summary>
        public static DbContext Create(string name) => name switch
        {
            "Auth" => new AuthContext(Config(DatabaseType.Auth)),
            "Character" => new CharacterContext(Config(DatabaseType.Character), DatabaseType.Character),
            "Social" => new SocialContext(Config(DatabaseType.Social)),
            "World" => new WorldContext(Config(DatabaseType.World), DatabaseType.World),
            _ => throw new ArgumentException($"no offline context '{name}' (known: {string.Join(", ", ContextNames)})", nameof(name))
        };

        /// <summary>
        /// The character context as a world server builds it for its own database (<c>DatabaseType.World</c>,
        /// <c>CharacterDatabase.Migrate</c> runs the character migrations on that connection too when the world keeps
        /// its own database).
        /// </summary>
        public static CharacterContext CreateCharacterOnWorldConnection()
            => new(Config(DatabaseType.World), DatabaseType.World);

        /// <summary>A configuration whose every connection string is <see cref="ConnectionString"/> (MySql), with the
        /// server version pinned first.</summary>
        private static DatabaseConfig Config(DatabaseType type)
        {
            PinServerVersion();
            var connection = new DatabaseConnectionString { Provider = DatabaseProvider.MySql, ConnectionString = ConnectionString };
            return type switch
            {
                DatabaseType.Auth => new DatabaseConfig { Auth = connection },
                DatabaseType.Character => new DatabaseConfig { Character = connection },
                DatabaseType.World => new DatabaseConfig { World = connection },
                DatabaseType.Social => new DatabaseConfig { Social = connection },
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }

        /// <summary>
        /// Puts <see cref="Version"/> into the version cache of <see cref="Extensions"/> for <see cref="ConnectionString"/>,
        /// so <c>UseConfiguration</c> never calls <c>ServerVersion.AutoDetect</c> (which would connect) for it. Only this
        /// one test-only connection string is added; entries for real connection strings are not touched.
        /// </summary>
        public static void PinServerVersion()
        {
            lock (pinLock)
            {
                if (pinned)
                    return;
                FieldInfo field = typeof(Extensions).GetField(VersionCacheField, BindingFlags.Static | BindingFlags.NonPublic);
                if (field?.GetValue(null) is not ConcurrentDictionary<string, ServerVersion> cache)
                    throw new InvalidOperationException($"{typeof(Extensions).FullName}.{VersionCacheField} (the per-connection-"
                        + "string server version cache) was not found or changed type; the offline database tests pin the "
                        + "MariaDB version through it so no connection is opened. Update Tests/Support/DatabaseOffline.cs.");
                cache[ConnectionString] = Version;
                pinned = true;
            }
        }

        /// <summary>The entity types of a model in a fixed order (ordinal by CLR type name, then by entity name for
        /// shared types), so goldens list them the same way on every run.</summary>
        public static List<IEntityType> EntityTypes(IModel model)
            => model.GetEntityTypes()
                .OrderBy(e => e.ClrType.Name, StringComparer.Ordinal)
                .ThenBy(e => e.Name, StringComparer.Ordinal)
                .ToList();

        /// <summary>
        /// The context's design-time model: the full model with every annotation, as migrations and
        /// <c>GenerateCreateScript()</c> see it. <c>context.Model</c> is the run-time (read-optimised) copy, which drops
        /// design-time-only annotations such as column collations.
        /// </summary>
        public static IModel DesignTimeModel(DbContext context) => context.GetService<IDesignTimeModel>().Model;

        /// <summary>
        /// True for the bookkeeping annotations EF Core's model-building conventions leave on the design-time model
        /// (named <c>&lt;Something&gt;Convention:&lt;Name&gt;</c>, for example
        /// <c>RelationshipDiscoveryConvention:NavigationCandidates</c>). They are the conventions' scratch state, not part
        /// of the schema, and their values print as EF Core's internal collection type names, so the goldens leave them
        /// out.
        /// </summary>
        public static bool IsConventionBookkeeping(string annotationName)
            => Regex.IsMatch(annotationName, @"^[A-Za-z]+Convention:");

        /// <summary>
        /// One entity's golden text: <c>IEntityType.ToDebugString(MetadataDebugStringOptions.LongDefault)</c> of the
        /// design-time model, without the convention bookkeeping lines (<see cref="IsConventionBookkeeping"/>). Nothing
        /// else is changed or reordered.
        /// </summary>
        public static string Dump(IEntityType entity)
        {
            IEnumerable<string> lines = entity.ToDebugString(MetadataDebugStringOptions.LongDefault)
                .Replace("\r\n", "\n").Split('\n')
                .Where(line => !IsConventionBookkeeping(line.TrimStart()));
            return string.Join("\n", lines);
        }

        /// <summary>The golden file name of one entity: its CLR type's short name (e.g. <c>AccountModel</c>).</summary>
        public static string GoldenName(IEntityType entity) => entity.HasSharedClrType ? entity.Name.Replace('.', '_') : entity.ClrType.Name;
    }
}
