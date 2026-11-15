namespace LandmarkEmulator.Database.Configuration
{
    public enum DatabaseType
    {
        Auth,
        Character,
        /// <summary>One world server's own database, lmemu_world_&lt;id&gt; (LandmarkEmulator.Database.World).</summary>
        World,
        /// <summary>The shared social service's own database, lmemu_social (trace/architecture/social-service.md §5.2).</summary>
        Social,
        /// <summary>The old name of <see cref="World"/> (the same value), kept for code written before the database split.</summary>
        Zone = World,
    }
}
