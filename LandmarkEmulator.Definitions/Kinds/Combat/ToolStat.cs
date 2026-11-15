// ToolStat.cs: the definition kind of the gathering tools' dig radius and swing speed (rewrite step S6, the hard-coded
// tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/combat/tool-stats.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>tool-stats</c>: one gathering tool's stats (Game/Combat/Abilities.Harvesting.cs): the dig radius in voxel-sized
    /// steps (decimetres; picks, pulverizers, extractors) and the harvest speed (stat 13: the held-button swing interval
    /// is 50 / speed seconds, so 50 is one swing a second). A tool not listed uses the server's default (10, 50). The
    /// file order carries no meaning; it is kept as the table had it.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId), Order = OrderMode.Free)]
    public sealed class ToolStat
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "tool-stats";

        /// <summary>The tool's item id.</summary>
        public uint ItemId { get; set; }
        /// <summary>The dig radius in decimetres.</summary>
        public double Radius { get; set; }
        /// <summary>The harvest speed (stat 13).</summary>
        public float Speed { get; set; }
        /// <summary>The tool's name and what it is known for (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
