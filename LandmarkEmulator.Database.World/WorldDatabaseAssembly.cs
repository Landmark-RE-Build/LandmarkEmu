using System.Reflection;

namespace LandmarkEmulator.Database.World
{
    /// <summary>
    /// Marker of the <c>LandmarkEmulator.Database.World</c> assembly and its root namespace (rewrite step M4). It gives
    /// the namespace a type, so other projects can import it in their <c>GlobalUsings.cs</c> before the world context
    /// moves in, and it is the handle tests use to find this assembly (<c>WorldDatabaseAssembly.Assembly</c>, e.g. for
    /// the migration-list checks). See README.md for what lives here.
    /// </summary>
    public static class WorldDatabaseAssembly
    {
        /// <summary>This assembly (the one that will hold the world context, its configurations and migrations).</summary>
        public static Assembly Assembly => typeof(WorldDatabaseAssembly).Assembly;
    }
}
