// The settings of the world database adoption (database split, docs/refactor-plan.md).

namespace LandmarkEmulator.Database.World.Legacy
{
    /// <summary>How <see cref="WorldDatabase.Migrate"/> adopts a database made before the split (<see cref="WorldAdoption"/>).</summary>
    public sealed record WorldAdoptionOptions
    {
        /// <summary>The pre-split world database this world's database replaces (named by key, lmemu_world_&lt;WORLD_KEY&gt;):
        /// case B moves its tables over when this world's database is missing or empty. Null: none.</summary>
        public string LegacyWorldDatabase { get; init; }

        /// <summary>True for the one world that imports a bare install's world rows from the character database's
        /// legacy_* tables (case C); by default the world with id 1.</summary>
        public bool ImportsLegacy { get; init; }
    }
}
