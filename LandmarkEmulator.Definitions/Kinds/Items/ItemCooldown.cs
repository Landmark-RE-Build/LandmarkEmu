// ItemCooldown.cs: the definition kind of the item abilities with a cooldown (rewrite step S6, the hard-coded tables
// to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/item-cooldowns.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>item-cooldowns</c>: an item ability's cooldown, sent in its caster info so the client greys the hotbar slot and
    /// counts it down itself (Game/Items/Consumables.cs; the firework consumables' shared cooldown stays in Fireworks).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(AbilityId), Order = OrderMode.Free)]
    public sealed class ItemCooldown
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "item-cooldowns";

        /// <summary>The item ability's id.</summary>
        public uint AbilityId { get; set; }
        /// <summary>The cooldown in seconds.</summary>
        public float Seconds { get; set; }
        /// <summary>The item's name (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
