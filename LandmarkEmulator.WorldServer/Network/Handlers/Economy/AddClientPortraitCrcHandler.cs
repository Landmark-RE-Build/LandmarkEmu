// AddClientPortraitCrcHandler.cs: the AddClientPortraitCrc 0x75 handler (rewrite Phase 4 lane L8, the per-family recipe
// in docs/packets/recipe.md; split out of MiscHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>AddClientPortraitCrc 0x75: the checksum of a portrait upload.</summary>
    public static class AddClientPortraitCrcHandler
    {
        /// <summary>
        /// AddClientPortraitCrc (0x75 {u32}): the checksum of the portrait the client is about to upload, kept by the
        /// commerce back end (in process <see cref="Game.Characters.Portraits.Announce"/>, or the commerce service). A short
        /// body is kept as 0, as before.
        /// </summary>
        [ZoneMessageHandler]
        public static void PortraitCrc(WorldSession session, AddClientPortraitCrc message)
            => Game.WorldChannel.WorldChannelServices.Commerce.PortraitCrc(session.Player, message.Crc);
    }
}
