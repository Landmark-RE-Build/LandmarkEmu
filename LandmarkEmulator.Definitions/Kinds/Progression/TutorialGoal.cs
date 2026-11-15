// TutorialGoal.cs: the definition kind of the advanced tutorial goals the live capture lacks (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data:
// data/definitions/progression/tutorial-goals.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>tutorial-goals</c>: one advanced tutorial goal (Getting Crafty, Building Block Basics, Modular Thinking) whose
    /// objectives come one at a time, in order. Its goal record is in the <c>achievements</c> kind
    /// (achievements/tutorial.json); this entry gives the chain, the steps and the reward items the world server uses.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class TutorialGoal
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "tutorial-goals";

        /// <summary>The goal id.</summary>
        public uint Id { get; set; }
        /// <summary>The name (client text id).</summary>
        public uint NameText { get; set; }
        /// <summary>The description (client text id).</summary>
        public uint DescriptionText { get; set; }
        /// <summary>The goal whose completion unlocks this one.</summary>
        public uint After { get; set; }
        /// <summary>The Journal icon.</summary>
        public uint Icon { get; set; }
        /// <summary>The Journal sort index.</summary>
        public uint Sort { get; set; }
        /// <summary>The objectives, in the order they are done.</summary>
        public List<TutorialGoalStep> Steps { get; set; } = new();
        /// <summary>Reward items given on completion.</summary>
        public List<uint> Items { get; set; } = new();
        /// <summary>Where the entry's values come from (the comments of the table it was moved from).</summary>
        public string Note { get; set; }
    }

    /// <summary>One step (objective) of a <see cref="TutorialGoal"/>.</summary>
    public sealed class TutorialGoalStep
    {
        /// <summary>The objective id.</summary>
        public uint Id { get; set; }
        /// <summary>The objective text (client text id).</summary>
        public uint Text { get; set; }
        /// <summary>The count to reach.</summary>
        public uint Required { get; set; }
        /// <summary>What the step asks for (the comment of the table line it was moved from).</summary>
        public string Note { get; set; }
    }
}
