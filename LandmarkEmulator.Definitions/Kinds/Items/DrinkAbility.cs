// DrinkAbility.cs: the definition kind of the drink abilities (rewrite step S6, the hard-coded tables to data files;
// docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/drink-abilities.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>drink-abilities</c>: an item ability that is drunk: using one plays the drinking clip (Game/Items/
    /// Consumables.cs, UsePotionAnimation).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(AbilityId))]
    public sealed class DrinkAbility
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "drink-abilities";

        /// <summary>The item ability's id.</summary>
        public uint AbilityId { get; set; }
        /// <summary>The drink's name (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
