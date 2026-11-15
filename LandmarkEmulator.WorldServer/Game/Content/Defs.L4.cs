// Defs.L4.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the Progression lane
// (L4) moves from hard-coded tables to data/definitions in step S6 (titles, membership, first-time events, ...), one
// Defs.X member per kind, read from the definition store as the main file's are (docs/refactor-plan.md, "Static data").
// Owned by L4 (pre-Phase-4 fixups).

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The goal tiers the capture lacks, with the tier that unlocks each (Achievements.Tiers.cs).</summary>
        public static DefinitionSet<GoalTier> GoalTiers => DefinitionStore.Current<GoalTier>();

        /// <summary>The advanced tutorial goals the capture lacks, their steps and rewards (Achievements.Tutorial.cs).</summary>
        public static DefinitionSet<TutorialGoal> TutorialGoals => DefinitionStore.Current<TutorialGoal>();

        /// <summary>The goals the world NPCs offer (Achievements.NpcQuests.cs).</summary>
        public static DefinitionSet<NpcQuestGoal> NpcQuestGoals => DefinitionStore.Current<NpcQuestGoal>();

        /// <summary>The Daily goals (DailyGoals.cs).</summary>
        public static DefinitionSet<DailyGoal> DailyGoals => DefinitionStore.Current<DailyGoal>();

        /// <summary>The help page each first-time event shows and where (FirstTimeEvents.cs).</summary>
        public static DefinitionSet<FirstTimeHelpPage> FirstTimeHelpPages => DefinitionStore.Current<FirstTimeHelpPage>();
    }
}
