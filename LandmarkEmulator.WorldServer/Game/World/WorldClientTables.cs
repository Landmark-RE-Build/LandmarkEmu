// WorldClientTables.cs: the client tables more than one World file reads with ClientTable<T> (step S10 of the rework,
// docs/refactor-plan.md "Static data"): their row types and the one way the World files open a table file.
namespace LandmarkEmulator.WorldServer.Game.World
{
    /// <summary>How the World files open a client table they read with <see cref="ClientTable{T}"/>.</summary>
    internal static class WorldClientTables
    {
        /// <summary>
        /// Reads one table file (columns by header name). The file is opened with <see cref="File.OpenText"/>, so a
        /// missing file throws the FileNotFoundException (or DirectoryNotFoundException) the line readers before step S10
        /// threw; a first line that is no header throws <see cref="ClientTableException"/>.
        /// </summary>
        public static ClientTable<T> Read<T>(string path) where T : class, new()
        {
            using StreamReader reader = File.OpenText(path);
            return ClientTable<T>.Parse(reader, Path.GetFileName(path));
        }
    }

    /// <summary>
    /// A row of the client's Resources/VoxelLayerPropertyGroups.txt: a cave placement's property group (the u32 at +33 of
    /// a ContinentCavePlacements record) → its cave biome (VoxelBiomes id) and tier. Caves reads it for the cavern biomes,
    /// WarpNetwork for the portal crystals' biome and layer.
    /// <para>
    /// Lenient. The id is nullable and BIOME_ID / TIER stay text, so each caller keeps its own parse: Caves skips a row
    /// whose biome does not read, WarpNetwork fails on such a row (as the line readers before step S10 did). A row that ends
    /// before TIER (TIER null) is skipped by both, as those readers skipped a row of fewer than three cells.
    /// </para>
    /// </summary>
    [ClientTable("VoxelLayerPropertyGroups.txt", Lenient = true)]
    internal sealed class VoxelLayerPropertyGroupsRow
    {
        /// <summary>ID: the property group (null when it does not read).</summary>
        public uint? Id { get; set; }
        /// <summary>BIOME_ID as text.</summary>
        public string BiomeId { get; set; }
        /// <summary>TIER as text (null when the row ends before it).</summary>
        public string Tier { get; set; }
    }
}
