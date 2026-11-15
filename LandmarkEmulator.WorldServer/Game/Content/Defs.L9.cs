// Defs.L9.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the Combat lane (L9)
// moves from hard-coded tables to data/definitions in step S6 (statuses, creature abilities, tool stats, ...), one
// Defs.X member per kind, read from the definition store as the main file's are (docs/refactor-plan.md, "Static data").
// Owned by L9 (pre-Phase-4 fixups).

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The gathering tools' dig radius and swing speed (Game/Combat/Abilities.cs).</summary>
        public static DefinitionSet<ToolStat> ToolStats => DefinitionStore.Current<ToolStat>();
        /// <summary>The timed combat states' rules (Game/Combat/Statuses.cs).</summary>
        public static DefinitionSet<StatusDefinition> Statuses => DefinitionStore.Current<StatusDefinition>();
        /// <summary>The creature props' ability lists (Game/Combat/CreatureAbilities.cs).</summary>
        public static DefinitionSet<CreatureAbilitySet> CreatureAbilitySets => DefinitionStore.Current<CreatureAbilitySet>();
    }
}
