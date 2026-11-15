// Defs.L8.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the Economy lane (L8)
// moves from hard-coded tables to data/definitions in step S6 (store products and bundles, ...), one Defs.X member per
// kind, read from the definition store as the main file's are (docs/refactor-plan.md, "Static data"). Owned by L8
// (pre-Phase-4 fixups).

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The products live's 2016 Marketplace sold, in the store's order (Store.cs).</summary>
        public static DefinitionSet<MarketplaceProduct> MarketplaceProducts => DefinitionStore.Current<MarketplaceProduct>();
    }
}
