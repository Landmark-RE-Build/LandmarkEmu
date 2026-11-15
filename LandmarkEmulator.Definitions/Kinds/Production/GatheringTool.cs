// GatheringTool.cs: the definition kind of the gathering tools with an extra effect (rewrite step S6, the hard-coded
// tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/production/gathering-tools.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>gathering-tools</c>: a gathering tool with an extra effect (Game/Production/Gathering.cs): a Charmed tool rolls
    /// its special finds at twice the chance, a speed-burst tool gives a short run speed buff after each use. The file
    /// order is the order of each effect's set.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId))]
    public sealed class GatheringTool
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "gathering-tools";

        /// <summary>The <see cref="Effect"/> values.</summary>
        public const string Charmed = "charmed", SpeedBurst = "speed-burst";

        /// <summary>The tool's item id.</summary>
        public uint ItemId { get; set; }
        /// <summary>The effect: <see cref="Charmed"/> or <see cref="SpeedBurst"/>.</summary>
        public string Effect { get; set; }
        /// <summary>The tool's name and its description's words (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
