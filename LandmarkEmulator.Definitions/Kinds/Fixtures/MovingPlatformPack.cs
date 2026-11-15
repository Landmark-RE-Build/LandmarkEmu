// MovingPlatformPack.cs: the definition kind of the placement packs that are moving platforms (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/fixtures/moving-platform-packs.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>moving-platform-packs</c>: one placement pack (PlacementPacks.txt) whose parts are a moving platform
    /// (Game/Fixtures/Props.Platforms.cs), keyed by the pack id.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(PackId))]
    public sealed class MovingPlatformPack
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "moving-platform-packs";

        /// <summary>The placement pack id (PlacementPacks.txt).</summary>
        public uint PackId { get; set; }
    }
}
