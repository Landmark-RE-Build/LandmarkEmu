namespace LandmarkEmulator.Shared.Game
{
    /// <summary>
    /// Ids for server-built items that are not in the live login list (the capture 44-CommandBase): their records are in
    /// data/definitions/items. <see cref="Cosmetics"/> and the world server's ServerItemIds both use this base.
    /// </summary>
    public static class OwnedItemIds
    {
        /// <summary>Far above every dump id (largest 4524) so a later find of a real id cannot collide.</summary>
        public const uint Base = 900000;
    }
}
