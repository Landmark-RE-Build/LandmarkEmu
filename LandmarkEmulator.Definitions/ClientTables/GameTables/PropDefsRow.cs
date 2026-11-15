// PropDefsRow.cs: a row of the client table PropDefs.txt for the shared GameTables facade (step S10, docs/refactor-plan.md
// "Static data"; Phase 4 core-unblock). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model), by header name instead of position.
namespace LandmarkEmulator.Definitions
{
    /// <summary>A placeable prop (furniture, crafting stations ...); items that place a prop name it.</summary>
    [ClientTable("PropDefs.txt", Key = nameof(Id))]
    public sealed class PropDefsRow
    {
        public uint Id { get; set; }
        public bool Trivial { get; set; }
        public uint NameStringId { get; set; }
        public float MinScale { get; set; }
        public float MaxScale { get; set; }
        [ClientColumn("IMAGESET_ID")]
        public uint ImageSetId { get; set; }
        public uint PlaceMode { get; set; }
        public bool DrawInPlayerTemplates { get; set; }
        public uint PropRecipeId { get; set; }
        public uint PlacementPackId { get; set; }
        public bool AllowUserRename { get; set; }
    }
}
