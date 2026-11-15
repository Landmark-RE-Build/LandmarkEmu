// StationPropOverride.cs: the definition kind of the props whose crafting station is not the one their name gives
// (rewrite step S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/production/station-prop-overrides.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>station-prop-overrides</c>: a prop and the crafting station it is. The server maps props to stations by name
    /// and model keyword (Game/Production/CraftingStations.cs, Build); an entry here wins over that rule.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(PropId), Order = OrderMode.Free)]
    public sealed class StationPropOverride
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "station-prop-overrides";

        /// <summary>The prop's id (a PropDefs row).</summary>
        public uint PropId { get; set; }
        /// <summary>The station it is (a CraftingStations row).</summary>
        public uint StationId { get; set; }
        /// <summary>Why the rule gets it wrong (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
