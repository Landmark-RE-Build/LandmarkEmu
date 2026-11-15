// NpcQuestGoal.cs: the definition kind of the Journal goals the server's world NPCs offer (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data:
// data/definitions/progression/npc-quest-goals.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>npc-quest-goals</c>: one goal a world NPC offers (Scout's Errand, Herbalist's Gift). Its goal record is in the
    /// <c>achievements</c> kind (achievements/npc-quests.json); this entry names its objective, count and reward.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class NpcQuestGoal
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "npc-quest-goals";

        /// <summary>The goal id.</summary>
        public uint Id { get; set; }
        /// <summary>Its one objective.</summary>
        public uint ObjectiveId { get; set; }
        /// <summary>The objective's count.</summary>
        public uint Required { get; set; }
        /// <summary>Lumens rewarded.</summary>
        public uint Lumens { get; set; }
        /// <summary>What the quest is (the comment of the table it was moved from).</summary>
        public string Note { get; set; }
    }
}
