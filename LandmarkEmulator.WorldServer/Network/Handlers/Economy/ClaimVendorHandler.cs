// ClaimVendorHandler.cs: the ClaimVendorBase 0x112 handlers (rewrite Phase 4 lane L8, the per-family recipe in
// docs/packets/recipe.md; a one-line forwarder since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ClaimVendorBase 0x112 (u32 sub): build-site vendors (<see cref="Vendors"/>, which ignores every request while
    /// vendor shops are off). A body shorter than the vendor guid is ignored, as before; a known sub too short for its
    /// fields and the client's other subs get the debug line the old handler wrote (<see cref="Unhandled"/>).
    /// </summary>
    [ZoneFamily(ZoneBase.ClaimVendor)]
    public static class ClaimVendorHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Any other sub, or a known one too short for its fields: the debug line of the old handler (the body after the
        /// sub, the vendor guid first), while vendor shops are on.
        /// </summary>
        private static void Unhandled(WorldSession session, uint sub, ReadOnlyMemory<byte> body)
        {
            if (Vendors.Enabled)
                log.Debug($"{session.Player.CharacterName}: vendor sub {sub}: {BitConverter.ToString(body.ToArray())}");
        }

        /// <summary>SetPriceRequest (sub 2).</summary>
        [ZoneMessageHandler]
        public static void SetPrice(WorldSession session, ClaimVendorSetPriceRequest request)
        {
            if (request.Truncated)
                return;
            if (request.FieldsTruncated)
                Unhandled(session, ClaimVendorSub.SetPriceRequest, request.Source);
            else
                Vendors.SetPriceRequest(session.Player, request.Vendor, request.ListingId, request.Price);
        }

        /// <summary>ListItemRequest (sub 4).</summary>
        [ZoneMessageHandler]
        public static void ListItem(WorldSession session, ClaimVendorListItemRequest request)
        {
            if (request.Truncated)
                return;
            if (request.FieldsTruncated)
                Unhandled(session, ClaimVendorSub.ListItemRequest, request.Source);
            else
                Vendors.ListItemRequest(session.Player, request.Vendor, request.Slot, request.Price, request.Count);
        }

        /// <summary>StopObserving (sub 6).</summary>
        [ZoneMessageHandler]
        public static void StopObserving(WorldSession session, ClaimVendorStopObserving request)
        {
            if (!request.Truncated)
                Vendors.StopObserving(session.Player, request.Vendor);
        }

        /// <summary>PurchaseItemRequest (sub 7).</summary>
        [ZoneMessageHandler]
        public static void PurchaseItem(WorldSession session, ClaimVendorPurchaseItemRequest request)
        {
            if (request.Truncated)
                return;
            if (request.FieldsTruncated)
                Unhandled(session, ClaimVendorSub.PurchaseItemRequest, request.Source);
            else
                Vendors.PurchaseItem(session.Player, request.Vendor, request.ListingId, request.Quantity);
        }

        /// <summary>Every other sub: the debug line, when the body holds at least the vendor guid.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            if (message.Body.Length >= 8)
                Unhandled(session, message.WireSub, message.Body);
        }
    }
}
