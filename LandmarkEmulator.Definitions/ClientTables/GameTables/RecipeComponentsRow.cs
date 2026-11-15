// RecipeComponentsRow.cs: a row of the client table RecipeComponents.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>One component of a recipe (or of a prop recipe, through a map).</summary>
    [ClientTable("RecipeComponents.txt", Key = nameof(Id))]
    public sealed class RecipeComponentsRow
    {
        public uint Id { get; set; }
        public uint RecipeId { get; set; }
        public uint SortOrder { get; set; }
        public uint ComponentType { get; set; }
        public uint ComponentId { get; set; }
        public uint ComponentCount { get; set; }
        public uint IconId { get; set; }
        public uint NameId { get; set; }
        public uint DescriptionId { get; set; }
    }
}
