// RecipeRecipeComponentMapsRow.cs: a row of the client table RecipeRecipeComponentMaps.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>A component another recipe lists for this one (e.g. every Lumen Station price).</summary>
    [ClientTable("RecipeRecipeComponentMaps.txt", Key = nameof(Id))]
    public sealed class RecipeRecipeComponentMapsRow
    {
        public uint Id { get; set; }
        public uint RecipeId { get; set; }
        public uint SortOrder { get; set; }
        public uint RecipeComponentId { get; set; }
    }
}
