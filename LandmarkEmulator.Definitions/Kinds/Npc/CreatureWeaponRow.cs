// CreatureWeaponRow.cs: the definition kind of the weapons in creatures' hands, one row per creature prop (rewrite step
// S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data:
// data/definitions/npc/creature-weapons.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>creature-weapons</c>: one creature kind that holds a weapon (Game/Npc/CreatureWeapons.cs, Rows): the creature
    /// prop that makes it and its ruin-template twins, its name and model, and the weapon actor with its tint and proof.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Prop))]
    public sealed class CreatureWeaponRow
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "creature-weapons";

        /// <summary>The creature prop (the v2 prop players place).</summary>
        public uint Prop { get; set; }
        /// <summary>Its ruin-template twins (landmark_ruin_npc_*), the same creature.</summary>
        public List<uint> Twins { get; set; } = new();
        /// <summary>The creature's name (PropDefs text).</summary>
        public string Creature { get; set; }
        /// <summary>Its model (Models.txt id, the creature prop's model in the prop list).</summary>
        public uint Model { get; set; }
        /// <summary>The weapon actor (a Wield_*.adr file).</summary>
        public string Weapon { get; set; }
        /// <summary>The actor's tint alias ("" = the actor's own default).</summary>
        public string Tint { get; set; }
        /// <summary>Why this weapon: [P] client data, [W] wiki / forum / dev posts, [I] inferred.</summary>
        public string Proof { get; set; }
    }
}
