// VeinSeer.cs: the definition kind of the tools that show the vein overlay while held (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/vein-seers.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>vein-seers</c>: a tool that, while equipped, shows every vein near the player (Game/Items/Consumables.cs, the
    /// Holoseeker tick).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId))]
    public sealed class VeinSeer
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "vein-seers";

        /// <summary>The tool's item id.</summary>
        public uint ItemId { get; set; }
        /// <summary>The tool's name and description (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
