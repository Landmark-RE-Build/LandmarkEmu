namespace LandmarkEmulator.Protocol
{
    /// <summary>
    /// Marker of the <c>LandmarkEmulator.Protocol</c> assembly and its root namespace (rewrite step M4). It gives the
    /// namespace a type, so other projects can import it in their <c>GlobalUsings.cs</c> before the packet models move
    /// in, and it is the handle the zone message registry and the tests use to find this assembly
    /// (<c>ProtocolAssembly.Assembly</c>) instead of naming one of its types. See README.md for what lives here.
    /// </summary>
    public static class ProtocolAssembly
    {
        /// <summary>This assembly (the one the registry scans for packet models).</summary>
        public static Assembly Assembly => typeof(ProtocolAssembly).Assembly;
    }
}
