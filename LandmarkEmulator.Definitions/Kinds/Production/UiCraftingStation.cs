// UiCraftingStation.cs: the definition kind of the crafting stations the client opens from its own UI (rewrite step
// S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/production/ui-crafting-stations.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>ui-crafting-stations</c>: a crafting station whose window the client opens itself, with no station prop in the
    /// world (Game/Production/Crafting.cs, UiStationOpened: only these count).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(StationId))]
    public sealed class UiCraftingStation
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "ui-crafting-stations";

        /// <summary>The station id (a CraftingStations row).</summary>
        public uint StationId { get; set; }
        /// <summary>Which station it is and where the client opens it (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
