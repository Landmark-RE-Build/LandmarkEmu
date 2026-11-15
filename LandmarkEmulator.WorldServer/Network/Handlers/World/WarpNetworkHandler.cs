// WarpNetworkHandler.cs: the WarpNetwork 0x113 handlers (rewrite Phase 4 lane L11, the per-family recipe in
// docs/packets/recipe.md; split out of MiscHandler unchanged in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// WarpNetwork 0x113 (u32 sub): the Spire's Local Travel network (<see cref="Game.World.WarpNetwork"/>). The family
    /// class: every sub but ClientRequest (4) goes to <see cref="Other"/>, which does nothing, as the old handler did; a
    /// request too short for its type, zone and world (<see cref="ZoneMessage.Truncated"/>) is ignored, as before.
    /// </summary>
    [ZoneFamily(ZoneBase.WarpNetwork)]
    public static class WarpNetworkHandler
    {
        /// <summary>WarpNetworkClientRequest (sub 4): the network asked for, or a warp.</summary>
        [ZoneMessageHandler]
        public static void ClientRequest(WorldSession session, WarpNetworkClientRequest request)
        {
            if (!request.Truncated)
                Game.World.WarpNetwork.Request(session.Player, request.Type, request.Zone, request.World, request.From, request.To,
                    request.Source);
        }

        /// <summary>Every other sub: not answered (and not logged), as before.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
        }
    }
}
