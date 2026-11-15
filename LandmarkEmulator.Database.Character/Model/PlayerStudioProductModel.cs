namespace LandmarkEmulator.Database.Character.Model
{
    /// <summary>
    /// A Player Studio product (Game.Commerce; docs/commerce.md): a player's design offered on the marketplace.
    /// Status: 0 waiting for peer review, 1 accepted (listed), 2 rejected, 3 removed by the owner.
    /// </summary>
    public class PlayerStudioProductModel
    {
        public ulong Id { get; set; }
        public ulong OwnerGuid { get; set; }
        /// <summary>The product's item: a design (ItemType 2) or a build site published to the gallery (ItemType 3, claim id).</summary>
        public ulong TemplateId { get; set; }
        public uint ItemType { get; set; } = 2;
        public string Name { get; set; }
        public string Description { get; set; }
        public string Headline { get; set; }
        public string Tags { get; set; }
        public uint Price { get; set; }
        public byte Status { get; set; }
        public uint Approvals { get; set; }
        public uint Rejections { get; set; }
        public DateTime CreatedAt { get; set; }
        /// <summary>
        /// When the product was listed (peer review or an admin accepted a design; a gallery listing is listed when
        /// created). Null for products listed before this column existed (2026-10-18): <see cref="CreatedAt"/> stands in.
        /// Read by the Showcase following digest (Game.ShowcaseFollow).
        /// </summary>
        public DateTime? ListedAt { get; set; }
        /// <summary>
        /// The world (ZoneServerId) a gallery listing belongs to (its <see cref="TemplateId"/> is that world's claim id):
        /// a world lists only its own claim listings and the ones made before the column existed (0). Designs (ItemType 2)
        /// are realm-wide and keep 0. Set by <c>CharacterContext</c> when a world adds a listing (decision D1).
        /// </summary>
        public uint WorldId { get; set; }
    }
}
