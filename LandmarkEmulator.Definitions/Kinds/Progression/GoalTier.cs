// GoalTier.cs: the definition kind of the goal tiers the live capture lacks (rewrite step S6, the hard-coded tables to
// data files; docs/refactor-plan.md, "Static data"). Data: data/definitions/progression/goal-tiers.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>goal-tiers</c>: one goal tier the AchievementInitialize capture does not hold, with the tier that unlocks it.
    /// Its goal record is in the <c>achievements</c> kind (achievements/tiers.json); this entry keeps the line it belongs
    /// to and how the record was made. The world server reads <see cref="After"/> (the unlock chain:
    /// AchievementAdd once the tier before is complete); the file's meta gives the provenance of every field.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class GoalTier
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "goal-tiers";

        /// <summary>The tier's goal id.</summary>
        public uint Id { get; set; }
        /// <summary>The captured goal its record is made from (the first tier of its line).</summary>
        public uint Model { get; set; }
        /// <summary>The tier whose completion unlocks this one.</summary>
        public uint After { get; set; }
        /// <summary>The objective's count (the wiki's).</summary>
        public uint Required { get; set; }
        /// <summary>Luminary Score points.</summary>
        public uint Points { get; set; }
        /// <summary>Lumens rewarded.</summary>
        public uint Lumens { get; set; }
        /// <summary>Extra reward items (recipe, title).</summary>
        public List<uint> Items { get; set; } = new();
        /// <summary>The objective text when it is not the model's + offset (0: the model's + offset).</summary>
        public uint ObjectiveText { get; set; }
        /// <summary>The name text when it is not the model's + offset (0: the model's + offset).</summary>
        public uint NameText { get; set; }
        /// <summary>Where the entry's values come from (the comments of the table it was moved from).</summary>
        public string Note { get; set; }
    }
}
