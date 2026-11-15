// BarrenRecipe.cs: the definition kind of the twelve "Recipe: Barren ..." items the Barren creatures drop (rewrite step
// S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/production/barren-recipes.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>barren-recipes</c>: one of the recipe items that teach a non-elite Barren creature prop, with the prop it
    /// teaches. The item's own record is in the <c>items</c> kind (items/barren-recipes.json); this entry is what the
    /// world server's drop roll and dev command read (Game/Production/BarrenRecipes.cs). The file order is the client's
    /// text order, and the drop roll picks by position in it, so it is kept.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId))]
    public sealed class BarrenRecipe
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "barren-recipes";

        /// <summary>The recipe item's id (one of the server's own item ids).</summary>
        public uint ItemId { get; set; }
        /// <summary>
        /// The item's name as the client's text <see cref="NameId"/> reads; only the dev command's log shows it (the
        /// client shows its own text).
        /// </summary>
        public string ItemName { get; set; }
        /// <summary>The creature prop the recipe teaches (a PropDefs row).</summary>
        public uint PropId { get; set; }
        /// <summary>The prop item that places that prop.</summary>
        public uint PropItemId { get; set; }
        /// <summary>The item's name text id.</summary>
        public uint NameId { get; set; }
        /// <summary>The item's description text id.</summary>
        public uint DescriptionId { get; set; }
        /// <summary>The item's icon (the prop's own image set).</summary>
        public uint ImageSetId { get; set; }
    }
}
