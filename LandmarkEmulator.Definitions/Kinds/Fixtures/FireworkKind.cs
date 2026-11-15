// FireworkKind.cs: the definition kind of the 22 firework consumables (rewrite step S6, the hard-coded tables to data
// files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/fixtures/fireworks-kinds.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>fireworks-kinds</c>: one firework consumable, in the order the world server indexes them (Game/Fixtures/
    /// Fireworks.cs: the Pack of Unstable Fireworks picks by position, so the order is kept). Its item record is in
    /// data/definitions/items/fireworks.json; this kind holds what the server's own code needs of it: the item id, its
    /// texts and icon, the ability id of ours a use casts and the emitter composite that plays.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(ItemId))]
    public sealed class FireworkKind
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "fireworks-kinds";

        /// <summary>The item id (a candidate only, unproven: lead L24).</summary>
        public uint ItemId { get; set; }
        /// <summary>The item's name as the client's text gives it (only the server's log and the fallback when the
        /// client's text file is missing show it; the item record in items/ keeps the text ids only).</summary>
        public string ItemName { get; set; }
        /// <summary>The item's name text id.</summary>
        public uint NameId { get; set; }
        /// <summary>The item's description text id.</summary>
        public uint DescriptionId { get; set; }
        /// <summary>The item's icon (ImageSets).</summary>
        public uint ImageSetId { get; set; }
        /// <summary>The ability a use casts (ours; live's ids are unknown, lead L25).</summary>
        public uint AbilityId { get; set; }
        /// <summary>The emitter composite effect that plays at the player.</summary>
        public uint Composite { get; set; }
    }
}
