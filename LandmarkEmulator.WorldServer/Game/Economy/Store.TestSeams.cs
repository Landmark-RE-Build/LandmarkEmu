// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of Store
// that the tests read or replace. The test assembly sees internal members (InternalsVisibleTo in
// LandmarkEmulator.WorldServer.csproj).
//
// Why they exist: the tests used to reach this state by reflection, with the member name as a string. The server
// rework moves and renames such members, and a string lookup then fails only when the test runs. With these accessors
// the tests name the member at compile time: a step that moves the field re-points the accessor (one line here), or
// the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its field); game code never calls them.
// Adding them changed no existing method (checked with tools/refactor/IlCompare).
namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Store
    {
        /// <summary>The store catalogue (<c>catalogue</c>; built on first use).</summary>
        internal static List<Item> CatalogueForTests { get => catalogue; set => catalogue = value; }

        /// <summary>Every store item, built on first use (<c>everything</c>; null until then).</summary>
        internal static List<Item> EverythingForTests { get => everything; set => everything = value; }

        /// <summary>The Marketplace catalogue (<c>MarketplaceProducts</c>, a hard-coded table of a private record: typed object, the tests only dump it).</summary>
        internal static object MarketplaceProductsForTests => MarketplaceProducts;

        /// <summary>The store's prop categories (<c>PropCategories</c>, read from the game data folder each call).</summary>
        internal static Dictionary<uint, string> PropCategoriesForTests(Func<uint, string> text) => PropCategories(text);
    }
}
