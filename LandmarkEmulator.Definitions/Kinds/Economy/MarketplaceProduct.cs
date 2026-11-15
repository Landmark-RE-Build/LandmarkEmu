// MarketplaceProduct.cs: the definition kind of the products live's 2016 Marketplace sold (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data:
// data/definitions/economy/marketplace-products.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>marketplace-products</c>: one product live's Marketplace sold in 2016 (launch to the last update). The world
    /// server's Showcase store (Game/Economy/Store.cs) prices these in Lumens and lists them in this order; the client's
    /// own store gets them as store bundles (Game/Economy/StoreBundles.cs).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Item))]
    public sealed class MarketplaceProduct
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "marketplace-products";

        /// <summary>The item sold (an item definition id).</summary>
        public uint Item { get; set; }
        /// <summary>Its Daybreak Cash price on live; 0 = priced from the Lumen Station's own recipe instead.</summary>
        public uint DaybreakCash { get; set; }
        /// <summary>The store section.</summary>
        public string Section { get; set; }
        /// <summary>The group within the section.</summary>
        public string Group { get; set; }
        /// <summary>The evidence for the price, as the Showcase page shows it.</summary>
        public string Source { get; set; }
    }
}
