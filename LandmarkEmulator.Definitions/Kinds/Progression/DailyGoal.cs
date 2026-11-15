// DailyGoal.cs: the definition kind of the Daily goals (rewrite step S6, the hard-coded tables to data files;
// docs/refactor-plan.md, "Static data"). Data: data/definitions/progression/daily-goals.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>daily-goals</c>: one Daily goal (Journal → Daily) a character can be given for a day. Its goal record is in
    /// the <c>achievements</c> kind; this entry gives its texts, count and reward.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class DailyGoal
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "daily-goals";

        /// <summary>The goal id.</summary>
        public uint Id { get; set; }
        /// <summary>The name (client text id).</summary>
        public uint NameText { get; set; }
        /// <summary>The objective text (client text id).</summary>
        public uint ObjectiveText { get; set; }
        /// <summary>The objective's count.</summary>
        public uint Required { get; set; }
        /// <summary>Lumens rewarded.</summary>
        public uint Lumens { get; set; }
        /// <summary>What the objective counts (the comment of the table line it was moved from).</summary>
        public string Note { get; set; }
    }
}
