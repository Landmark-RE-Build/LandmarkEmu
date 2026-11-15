// SiftedBag.cs: the definition kind of the bags of sifted material (rewrite step S6, the hard-coded tables to data
// files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/sifted-bags.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>sifted-bags</c>: a bag of sifted material and the highest resource tier inside it. Opening one gives a random
    /// handful of the raw resources up to that tier (Game/Items/ItemUses.cs; the tiers stay in code there).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId), Order = OrderMode.Free)]
    public sealed class SiftedBag
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "sifted-bags";

        /// <summary>The bag's item id.</summary>
        public uint ItemId { get; set; }
        /// <summary>The highest resource tier inside (1 to 4; from the bag's description).</summary>
        public int TopTier { get; set; }
        /// <summary>The bag's name (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
