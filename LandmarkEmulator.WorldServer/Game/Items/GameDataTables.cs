// GameDataTables.cs: the item and production systems' way to read a client table from the game data folder as typed
// rows (step S10 of the rework, docs/refactor-plan.md "Static data"): ClientTable<T> with the missing-file rules of the
// untyped reader it replaces (GameDataFiles.Rows).

namespace LandmarkEmulator.WorldServer.Game.Items
{
    /// <summary>
    /// Typed rows of a client table in the GameDataPath folder (<see cref="GameDataFiles.PathOf"/>), read with
    /// <see cref="ClientTable{T}"/> from the file its row type's <see cref="ClientTableAttribute"/> names. As
    /// <see cref="GameDataFiles.Rows"/> did: a missing file gives no rows and a warning, an unreadable one (here also a
    /// header that lacks a column the row type reads) no rows and an error, so a feature that depends on a table just
    /// stays off. The caller caches the result.
    /// </summary>
    public static class GameDataTables
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>The rows of <typeparamref name="T"/>'s table, in file order (empty when it cannot be read).</summary>
        public static IReadOnlyList<T> Rows<T>() where T : class, new()
        {
            string fileName = ClientTable<T>.DeclaredFileName;
            string path = GameDataFiles.PathOf(fileName);
            if (!File.Exists(path))
            {
                log.Warn($"Game data table {fileName} not found at {path}.");
                return Array.Empty<T>();
            }
            try
            {
                return ClientTable<T>.Load(Path.GetDirectoryName(path), fileName).Rows;
            }
            catch (Exception e)
            {
                log.Error(e, $"Could not read game data table {fileName}.");
                return Array.Empty<T>();
            }
        }
    }
}
