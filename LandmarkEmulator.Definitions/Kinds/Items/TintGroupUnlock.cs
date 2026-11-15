// TintGroupUnlock.cs: the definition kind of the Parlor's tint groups and the item that unlocks each (rewrite step S6,
// the hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/tint-group-unlocks.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>tint-group-unlocks</c>: one row of the client's ArtTintGroupUnlock table with its ArtTintGroupUnlockTint rows: a
    /// group of tints and the item that unlocks them (Game/Items/Unlockers.cs). The two tables are not in the server's
    /// game data folder, so the server keeps its own copy here.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Group))]
    public sealed class TintGroupUnlock
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "tint-group-unlocks";

        /// <summary>The group id (ArtTintGroupUnlock ID; ArtTintGroupUnlockTint UNLOCK_GROUP_ID).</summary>
        public uint Group { get; set; }
        /// <summary>The item that unlocks the group (UNLOCKING_ITEM_ID).</summary>
        public uint UnlockingItemId { get; set; }
        /// <summary>The group's ArtTint ids (ArtTintGroupUnlockTint ART_TINT_ID), in the order the server keeps them.</summary>
        public List<uint> Tints { get; set; } = new();
        /// <summary>The group's description (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
