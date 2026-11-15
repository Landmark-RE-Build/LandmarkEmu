// StorageExpansion.cs: the definition kind of the storage expansion items (rewrite step S6, the hard-coded tables to
// data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/storage-expansions.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>storage-expansions</c>: an item that raises one storage size by a step when used, up to a most (the bag, the
    /// vault, the design storage; Game/Items/ItemUses.cs). The size itself is an unlock of the character (Unlocks).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId), Order = OrderMode.Free)]
    public sealed class StorageExpansion
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "storage-expansions";

        /// <summary>The expansion item's id.</summary>
        public uint ItemId { get; set; }
        /// <summary>The storage's name, as the server's log and refusal show it (Inventory, Vault, Design).</summary>
        public string Name { get; set; }
        /// <summary>The unlock kind that holds the size (Game/Items/Unlocks.cs: BagSize, VaultSize, DesignStorage).</summary>
        public uint UnlockKind { get; set; }
        /// <summary>The size of a new character (slots; voxels for the design storage).</summary>
        public uint Start { get; set; }
        /// <summary>How much one use adds.</summary>
        public uint Step { get; set; }
        /// <summary>The most the size can reach.</summary>
        public uint Max { get; set; }
        /// <summary>The inventory container whose size it is (0 the bag, 1 the vault); 4294967295 (none) for the design storage.</summary>
        public uint Container { get; set; }
    }
}
