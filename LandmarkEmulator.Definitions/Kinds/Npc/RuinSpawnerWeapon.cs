// RuinSpawnerWeapon.cs: the definition kind of the ruin spawners and the creature prop whose weapon each one uses
// (rewrite step S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data:
// data/definitions/npc/ruin-spawner-weapons.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>ruin-spawner-weapons</c>: one ruin spawner (Game/Npc/CreatureWeapons.cs, RuinSpawners): its role name, its
    /// model and the creature prop (a <c>creature-weapons</c> row) whose weapon its creatures hold.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Spawner))]
    public sealed class RuinSpawnerWeapon
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "ruin-spawner-weapons";

        /// <summary>The ruin spawner prop.</summary>
        public uint Spawner { get; set; }
        /// <summary>Its role name ("Barren Melee"; the prop's name is "Spawner: Ruins: Barren Melee (100 Limit)").</summary>
        public string Name { get; set; }
        /// <summary>Its model (Models.txt id).</summary>
        public uint Model { get; set; }
        /// <summary>The creature prop whose weapon it uses (the first prop of a creature-weapons row).</summary>
        public uint As { get; set; }
    }
}
