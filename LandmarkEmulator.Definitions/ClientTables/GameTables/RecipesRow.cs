// RecipesRow.cs: a row of the client table Recipes.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>A crafting recipe: makes ItemCount of ItemDefinitionId.</summary>
    [ClientTable("Recipes.txt", Key = nameof(Id))]
    public sealed class RecipesRow
    {
        public uint Id { get; set; }
        public uint SortOrder { get; set; }
        public uint ItemDefinitionId { get; set; }
        public uint ItemCount { get; set; }
        public uint RewardSetId { get; set; }
        public uint RecipeType { get; set; }
        public uint RecipeGroupId { get; set; }
        public uint RecipeRaceId { get; set; }
        public float CastingTime { get; set; }
        public bool DefaultLearned { get; set; }
        public bool AllowCatalyst { get; set; }
        public uint StackSize { get; set; }
        public uint OverrideNameId { get; set; }
        public uint TrackerAchievementId { get; set; }
        public float CooldownTime { get; set; }
        public uint VisibilityRequirementId { get; set; }
        public bool CanCraftWithoutStation { get; set; }
        public uint MaxQueue { get; set; }
    }
}
