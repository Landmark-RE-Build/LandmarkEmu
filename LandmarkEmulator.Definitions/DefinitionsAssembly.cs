namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Marker of the <c>LandmarkEmulator.Definitions</c> assembly and its root namespace (rewrite step M4). It gives the
    /// namespace a type, so other projects can import it in their <c>GlobalUsings.cs</c> before the definition store
    /// moves in, and it is the handle the definition-kind scan and the tests use to find this assembly
    /// (<c>DefinitionsAssembly.Assembly</c>). See README.md for what lives here.
    /// </summary>
    public static class DefinitionsAssembly
    {
        /// <summary>This assembly (the one scanned for <c>[DefinitionKind]</c> types).</summary>
        public static Assembly Assembly => typeof(DefinitionsAssembly).Assembly;
    }
}
