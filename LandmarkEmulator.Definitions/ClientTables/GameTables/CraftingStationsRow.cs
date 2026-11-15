// CraftingStationsRow.cs: a row of the client table CraftingStations.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>A crafting station kind.</summary>
    [ClientTable("CraftingStations.txt", Key = nameof(Id))]
    public sealed class CraftingStationsRow
    {
        public uint Id { get; set; }
        [ClientColumn("NAME")]
        public uint NameId { get; set; }
        public uint DescriptionId { get; set; }
        public uint CraftingStationTypeId { get; set; }
        public uint Param1 { get; set; }
        public uint Param2 { get; set; }
        public float FloatParam1 { get; set; }
        public float FloatParam2 { get; set; }
        public string CodeFactoryName { get; set; }
        public bool Private { get; set; }
        public uint StationAnimStart { get; set; }
        public uint StationAnimStop { get; set; }
        public uint CraftersFxId { get; set; }
        public string Description { get; set; }
        public uint PlayerAnimStart { get; set; }
        public uint PlayerAnimStop { get; set; }
        public bool IsGlobal { get; set; }
    }
}
