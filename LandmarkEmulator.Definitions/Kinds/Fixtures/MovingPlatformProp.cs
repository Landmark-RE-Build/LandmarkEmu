// MovingPlatformProp.cs: the definition kind of the moving platforms' props, the moving part and the docks (rewrite
// step S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/fixtures/moving-platform-props.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>moving-platform-props</c>: one prop of the moving-platform packs, keyed by its prop id: the part that moves, or
    /// a dock it stops at (Game/Fixtures/Props.Platforms.cs).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(PropId))]
    public sealed class MovingPlatformProp
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "moving-platform-props";

        /// <summary>The prop id (PropDefs).</summary>
        public uint PropId { get; set; }
        /// <summary>True for a dock, false for the moving part.</summary>
        public bool Dock { get; set; }
    }
}
