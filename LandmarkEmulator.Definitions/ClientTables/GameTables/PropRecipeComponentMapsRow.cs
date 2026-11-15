// PropRecipeComponentMapsRow.cs: a row of the client table PropRecipeComponentMaps.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>A component of a prop recipe.</summary>
    [ClientTable("PropRecipeComponentMaps.txt", Key = nameof(Id))]
    public sealed class PropRecipeComponentMapsRow
    {
        public uint Id { get; set; }
        public uint PropRecipeId { get; set; }
        public uint SortOrder { get; set; }
        public uint RecipeComponentId { get; set; }
    }
}
