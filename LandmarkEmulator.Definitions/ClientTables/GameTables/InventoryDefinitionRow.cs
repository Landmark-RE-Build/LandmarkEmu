// InventoryDefinitionRow.cs: a row of the client table InventoryDefinition.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>One slot of an inventory kind.</summary>
    [ClientTable("InventoryDefinition.txt", Key = nameof(Id))]
    public sealed class InventoryDefinitionRow
    {
        public uint Id { get; set; }
        public uint InventoryType { get; set; }
        public uint SlotNumber { get; set; }
        public uint SlotTypeId { get; set; }
        public uint SlotId { get; set; }
        public uint SlotValue { get; set; }
        public uint Param2 { get; set; }
        public uint SortOrder { get; set; }
    }
}
