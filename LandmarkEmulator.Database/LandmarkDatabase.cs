// The shared base of the EF Core databases (docs/refactor-plan.md, "Database split").
using LandmarkEmulator.Database.Configuration;
using Microsoft.EntityFrameworkCore;
using NLog;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LandmarkEmulator.Database
{
    /// <summary>
    /// What every EF Core database of the solution does the same way: make a short-lived context per query or change
    /// set (<see cref="NewContext"/>), run one change set and save it (<see cref="Save(Action{TContext})"/>), write
    /// chosen fields of a row without loading it (<see cref="SaveFields{T}"/>), and apply pending migrations at start
    /// (<see cref="Migrate"/>) under the server-wide <see cref="MigrationLock"/>. The derived class says how a context is
    /// made, which connection it migrates, the word its migration log line uses and whether a failed save is logged.
    /// </summary>
    /// <typeparam name="TContext">The EF Core context of this database.</typeparam>
    public abstract class LandmarkDatabase<TContext> where TContext : DbContext
    {
        /// <summary>Named after the derived class (as each database's own class logger was).</summary>
        protected ILogger Log { get; }

        protected readonly IDatabaseConfig config;

        /// <summary>The connection this database migrates (<see cref="Migrate"/>).</summary>
        private readonly DatabaseType type;

        /// <summary>The word of the migration log line ("Applying 2 character database migration(s)...").</summary>
        private readonly string migrationLabel;

        protected LandmarkDatabase(IDatabaseConfig config, DatabaseType type, string migrationLabel)
        {
            Log = LogManager.GetLogger(GetType().FullName);
            this.config = config;
            this.type = type;
            this.migrationLabel = migrationLabel;
        }

        /// <summary>A new context on this database's connection (the caller disposes it).</summary>
        protected abstract TContext CreateContext();

        /// <summary>
        /// The error line logged when a <see cref="Save(Action{TContext})"/> fails, or null when a failed save is not
        /// logged here (the exception still reaches the caller).
        /// </summary>
        protected virtual string SaveFailedLog => null;

        /// <summary>A context for a short query or update (the caller disposes it).</summary>
        public TContext NewContext() => CreateContext();

        /// <summary>
        /// Runs one change set in its own context and saves it. Most callers fire and forget the returned task, so with a
        /// <see cref="SaveFailedLog"/> a failure is logged here (otherwise it would vanish unobserved and the change would
        /// silently not persist) and rethrown for any caller that does await it.
        /// </summary>
        public Task Save(Action<TContext> action) => Save(CreateContext, action);

        /// <summary><see cref="Save(Action{TContext})"/> in a context made by <paramref name="create"/>.</summary>
        protected async Task Save(Func<TContext> create, Action<TContext> action)
        {
            if (SaveFailedLog == null)
            {
                using var context = create();
                action.Invoke(context);
                await context.SaveChangesAsync();
                return;
            }

            try
            {
                await using var context = create();
                action.Invoke(context);
                await context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Log.Error(e, SaveFailedLog);
                throw;
            }
        }

        /// <summary>
        /// A partial update without loading the row: <paramref name="stub"/> carries the row's key, <paramref name="set"/>
        /// gives the new values, and only <paramref name="fields"/> are written (they are marked modified: without that,
        /// EF Core writes only fields whose value differs from the stub's defaults, so e.g. moving an item to the bag,
        /// container 0 slot 0, was silently not saved).
        /// </summary>
        public Task SaveFields<T>(T stub, Action<T> set, params string[] fields) where T : class
            => Save(c => Update(c, stub, set, fields));

        /// <summary>Attaches <paramref name="stub"/>, applies <paramref name="set"/> and marks <paramref name="fields"/> modified.</summary>
        protected static void Update<T>(DbContext context, T stub, Action<T> set, string[] fields) where T : class
        {
            context.Attach(stub);
            set(stub);
            var entry = context.Entry(stub);
            foreach (string field in fields)
                entry.Property(field).IsModified = true;
        }

        /// <summary>Applies this database's pending migrations, under its <see cref="MigrationLock"/>.</summary>
        public virtual void Migrate() => Migrate(CreateContext, type, migrationLabel);

        /// <summary>
        /// Applies the pending migrations of a context made by <paramref name="create"/> on the <paramref name="connection"/>
        /// database, under that database's <see cref="MigrationLock"/>, and logs them
        /// ("Applying 2 &lt;label&gt; database migration(s)..." and one line per migration). Nothing is logged when none is
        /// pending.
        /// </summary>
        protected void Migrate(Func<TContext> create, DatabaseType connection, string label)
        {
            using (MigrationLock.Acquire(config.GetConnectionString(connection).ConnectionString, Log))
                MigrateUnlocked(create, label);
        }

        /// <summary>The body of <see cref="Migrate(Func{TContext}, DatabaseType, string)"/>, for a caller that already
        /// holds the database's <see cref="MigrationLock"/> (a second GET_LOCK of the same name on another connection
        /// would wait for itself).</summary>
        protected void MigrateUnlocked(Func<TContext> create, string label)
        {
            using var context = create();

            List<string> migrations = context.Database.GetPendingMigrations().ToList();
            if (migrations.Count > 0)
            {
                Log.Info($"Applying {migrations.Count} {label} database migration(s)...");
                foreach (string migration in migrations)
                    Log.Info(migration);

                context.Database.Migrate();
            }
        }
    }
}
