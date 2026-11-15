// CraftingStationRecipeMappingsRow.cs: a row of the client table CraftingStationRecipeMappings.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>A recipe a crafting station makes.</summary>
    [ClientTable("CraftingStationRecipeMappings.txt", Key = nameof(Id))]
    public sealed class CraftingStationRecipeMappingsRow
    {
        public uint Id { get; set; }
        public uint CraftingStationId { get; set; }
        public uint RecipeId { get; set; }
    }
}
