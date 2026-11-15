// DefinitionsConfig.cs: the "Definitions" settings of a server that reads definitions (WorldServer.json,
// AuthServer.json): where the definition files are and which source to read (rewrite steps S5 and S7;
// docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>Where a server takes its definitions from.</summary>
    public enum DefinitionSourceKind
    {
        /// <summary>The definition files (<see cref="DefinitionsConfig.Path"/>): the shipped baseline.</summary>
        Files,

        /// <summary>
        /// The world database's definition tables (definition_kind, definition, definition_history): the shipped baseline
        /// plus the server owner's edits. At start the tables are seeded from the files (first start) or merged with a newer
        /// shipped baseline (<see cref="DefinitionSeeder"/>), then read. Only a world server with a world database has
        /// them; the login server always reads the files (character-select looks are account-wide, not one world's).
        /// </summary>
        Database,
    }

    /// <summary>
    /// The <c>Definitions</c> settings: <c>Definitions:Path</c> and <c>Definitions:Source</c>. Both servers ship the
    /// definition files beside their program (the build and the publish output carry <c>data/definitions</c>, copied
    /// from the repository's folder by each server's project file), so the defaults need no setting.
    /// </summary>
    public sealed class DefinitionsConfig
    {
        /// <summary>The folder of the shipped definition files, relative to the program's folder.</summary>
        public const string DefaultFolder = "data/definitions";

        /// <summary>
        /// The definitions folder. Empty (the default): <see cref="DefaultFolder"/> beside the program. A relative path
        /// is taken from the program's folder, not the working directory, so a service started from anywhere finds it.
        /// </summary>
        public string Path { get; set; } = "";

        /// <summary>
        /// Which source to read: <see cref="DefinitionSourceKind.Files"/> (the default; a server started without the
        /// setting reads the files as it always did) or <see cref="DefinitionSourceKind.Database"/>.
        /// </summary>
        public DefinitionSourceKind Source { get; set; } = DefinitionSourceKind.Files;

        /// <summary>The full path of the definitions folder for a program in <paramref name="programFolder"/> (default: this one's).</summary>
        public string ResolvedPath(string programFolder = null)
        {
            programFolder ??= AppContext.BaseDirectory;
            string folder = string.IsNullOrWhiteSpace(Path) ? DefaultFolder : Path.Trim();
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(programFolder, folder));
        }
    }
}
