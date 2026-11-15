// MarketplaceImageHandler.cs: the MarketplaceImageBase 0x107 handlers (rewrite Phase 4 lane L7, the per-family recipe
// in docs/packets/recipe.md; a one-line forwarder since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// MarketplaceImageBase 0x107 (u16 sub): design and build-site screenshots (<see cref="Templates.StoreImage"/>). The
    /// family class: the client sends no other sub; any other is counted as unanswered in <see cref="Other"/>, as the
    /// old handler did.
    /// </summary>
    [ZoneFamily(ZoneBase.MarketplaceImage)]
    public static class MarketplaceImageHandler
    {
        /// <summary>UploadRequest (sub 1): keep the shot; nothing is answered.</summary>
        [ZoneMessageHandler]
        public static void UploadRequest(WorldSession session, MarketplaceImageUploadRequest request)
        {
            if (request.Truncated)
                Templates.UnreadableImage(session.Player, request.ReadError);
            else
                Templates.StoreImage(session.Player, request);
        }

        /// <summary>Every other sub: counted as unanswered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => OpcodeStats.Unanswered("MarketplaceImage 0x107", message.Sub);
    }
}
