// CreatureAbilitySet.cs: the definition kind of the creature props' ability lists (rewrite step S6, the hard-coded
// tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/combat/creature-ability-sets.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>creature-ability-sets</c>: one creature prop's abilities in Combat Node order ("perform Ability 1" is the first;
    /// Game/Combat/CreatureAbilities.cs). The world server looks a creature up by its prop name, ignoring case. The file
    /// order carries no meaning; it is kept as the table had it.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Creature), Order = OrderMode.Free)]
    public sealed class CreatureAbilitySet
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "creature-ability-sets";

        /// <summary>The creature prop's name (PropDefs / item names), as the world server names story creatures.</summary>
        public string Creature { get; set; }
        /// <summary>The abilities, in Combat Node order.</summary>
        public List<CreatureAbilityEntry> Abilities { get; set; } = new();
        /// <summary>Where the list comes from and the abilities' names (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }

    /// <summary>One ability of a <see cref="CreatureAbilitySet"/>.</summary>
    public sealed class CreatureAbilityEntry
    {
        /// <summary>The ability's name (0.695 client text id; 0 for the shield block, which has no name text).</summary>
        public uint Name { get; set; }
        /// <summary>The rank (1, 2, 3; 0 = unranked).</summary>
        public int Rank { get; set; }
        /// <summary>What it does: a name of the world server's <c>CreatureAbilities.Role</c> enum (Attack, Strong, Heal,
        /// Block, Fizzle).</summary>
        public string Role { get; set; }
    }
}
