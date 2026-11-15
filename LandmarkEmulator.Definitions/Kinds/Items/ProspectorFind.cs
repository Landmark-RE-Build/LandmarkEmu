// ProspectorFind.cs: the definition kind of the resources the two prospecting tools look for (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/prospector-finds.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>prospector-finds</c>: a raw resource one of the prospecting tools finds (Game/Items/Consumables.cs): the Ore
    /// Prospector the raw ores, the Ground Sounder the gems and rare stones. The file order is the order of each tool's
    /// set.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId))]
    public sealed class ProspectorFind
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "prospector-finds";

        /// <summary>The <see cref="Detector"/> values: the two tools.</summary>
        public const string OreProspector = "Ore Prospector", GroundSounder = "Ground Sounder";

        /// <summary>The resource's item id (the vein's item).</summary>
        public uint ItemId { get; set; }
        /// <summary>The tool that finds it: <see cref="OreProspector"/> or <see cref="GroundSounder"/>.</summary>
        public string Detector { get; set; }
        /// <summary>The resource's name (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
