// ClientTableFixtures.cs: where the synthetic client-table fixtures are (Data/ClientTables/README.md; step S10 of
// docs/refactor-plan.md, "Static data"; Phase 4 core-unblock).
namespace LandmarkEmulator.Tests.Support
{
    /// <summary>The fixture folders under <c>Data/ClientTables/</c>, as copied to the test output.</summary>
    public static class ClientTableFixtures
    {
        /// <summary>The folder of one owner's fixtures: <c>"core"</c> or a lane (<c>"L5"</c>).</summary>
        public static string Folder(string owner) => Path.Combine(AppContext.BaseDirectory, "Data", "ClientTables", owner);
    }
}
