// PacketDumps.cs: the replayed live packet captures the tests read (rewrite step S5; docs/refactor-plan.md, "Static
// data"). They left the world server's Resources in S5: the server sends its definitions from data/definitions, and
// the captures stay here as the input of the codec, converter, parser and golden tests.

namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// <c>LandmarkEmulator.Tests/Data/PacketDumps</c>: the captured packets (each a whole server packet, opcode first,
    /// except <c>PropTints.bin</c>, which starts at the sub), read from the checkout. Nothing else may be put in the
    /// folder: <c>Packets/ParserGoldenTests</c> decodes every file in it.
    /// </summary>
    public static class PacketDumps
    {
        /// <summary>The folder, in the checkout.</summary>
        public static string Folder => Repo.PathOf("LandmarkEmulator.Tests", "Data", "PacketDumps");

        /// <summary>The path of one capture.</summary>
        public static string PathOf(string name) => Path.Combine(Folder, name);

        /// <summary>The bytes of one capture.</summary>
        public static byte[] Read(string name) => File.ReadAllBytes(PathOf(name));
    }
}
