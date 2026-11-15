// Defs.L10.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the Npc and characters
// lane (L10) moves from hard-coded tables to data/definitions in step S6 (creature kinds and weapons, pets, NPCs,
// emotes, ...), one Defs.X member per kind, read from the definition store as the main file's are
// (docs/refactor-plan.md, "Static data"). Owned by L10 (pre-Phase-4 fixups).

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The pets the figurines summon, in the table's order (Game/Npc/Pets.cs).</summary>
        public static DefinitionSet<PetFigurine> PetFigurines => DefinitionStore.Current<PetFigurine>();
        /// <summary>The emote words' chat lines, in the table's order (Game/Characters/Emotes.cs).</summary>
        public static DefinitionSet<EmoteLine> EmoteLines => DefinitionStore.Current<EmoteLine>();
        /// <summary>The creature kinds the dev command names, in the table's order (Game/Npc/Creatures.cs).</summary>
        public static DefinitionSet<CreatureKind> CreatureKinds => DefinitionStore.Current<CreatureKind>();
        /// <summary>The admin menu's named creature aliases, in its order (Game/Npc/Creatures.cs).</summary>
        public static DefinitionSet<CreatureDevKind> CreatureDevKinds => DefinitionStore.Current<CreatureDevKind>();
        /// <summary>The weapons in creatures' hands, one row per creature prop, in the table's order (Game/Npc/CreatureWeapons.cs).</summary>
        public static DefinitionSet<CreatureWeaponRow> CreatureWeaponRows => DefinitionStore.Current<CreatureWeaponRow>();
        /// <summary>The ruin spawners and the creature prop whose weapon each uses, in the table's order (Game/Npc/CreatureWeapons.cs).</summary>
        public static DefinitionSet<RuinSpawnerWeapon> RuinSpawnerWeapons => DefinitionStore.Current<RuinSpawnerWeapon>();
    }
}
