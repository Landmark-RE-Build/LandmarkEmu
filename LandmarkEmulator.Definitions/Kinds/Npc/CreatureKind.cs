// CreatureKind.cs: the definition kind of the world's own creature kinds that the dev command "creature" names (rewrite
// step S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data:
// data/definitions/npc/creature-kinds.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>creature-kinds</c>: one creature kind by its dev name (Game/Npc/Creatures.cs, the dev command "creature" and the
    /// story spawners' name matches): its name, model and fight values. These kinds are plain melee creatures (no
    /// behaviour, mine, healer, projectile or prop of their own). The dev name is matched ignoring case.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class CreatureKind
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "creature-kinds";

        /// <summary>The dev name, e.g. <c>kobold</c> (the <c>creature</c> command's argument).</summary>
        public string Id { get; set; }
        /// <summary>The creature's name over its head.</summary>
        public string Name { get; set; }
        /// <summary>Its model (Models.txt row).</summary>
        public uint Model { get; set; }
        /// <summary>Its hit points.</summary>
        public uint MaxHealth { get; set; }
        /// <summary>The damage of one hit.</summary>
        public uint Damage { get; set; }
        /// <summary>Its kill-loot key (loot/creature-kills.json); <c>none</c> / empty = no bag rolls.</summary>
        public string LootKey { get; set; }
    }
}
