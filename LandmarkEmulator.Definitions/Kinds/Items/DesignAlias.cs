// DesignAlias.cs: the definition kind of the design items whose template file has another name (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/design-aliases.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>design-aliases</c>: a design item whose client template (.otd) is not named after the item. The world server
    /// (Game/Items/ItemUses.cs) matches a design item to the template of the same name, letters and digits only; an
    /// entry here names the template for an item whose name matches none (only the unambiguous ones).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemName), Order = OrderMode.Free)]
    public sealed class DesignAlias
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "design-aliases";

        /// <summary>
        /// The design item's name, exactly as the client's text gives it (the server compares the item's name text with
        /// it, so it is the key).
        /// </summary>
        public string ItemName { get; set; }
        /// <summary>The template's file name without the extension.</summary>
        public string File { get; set; }
    }
}
