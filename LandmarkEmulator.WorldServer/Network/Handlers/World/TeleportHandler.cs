// TeleportHandler.cs: the TeleportBase 0xFC handlers, one per client message (rewrite Phase 4 lane L11, the per-family
// recipe in docs/packets/recipe.md; split out of MiscHandler unchanged in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// TeleportBase 0xFC (u8 sub): the Travel window, the travel queue, teleporter areas and the Lost Crystal's trips
    /// (<see cref="Game.World.Travel"/>). The family class: the subs without a request model (the server's own 1, 3, 5
    /// and 0x0C, unknown ones) go to <see cref="Other"/>, which logs them as the old switch's default did; a request too
    /// short for its fields (<see cref="ZoneMessage.Truncated"/>) is ignored, as before.
    /// </summary>
    [ZoneFamily(ZoneBase.Teleport)]
    public static class TeleportHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>A request the server does not serve: the Info line the old switch's default wrote.</summary>
        private static void Unhandled(uint sub, ReadOnlyMemory<byte> body)
            => log.Info($"Teleport request 0x{sub:X2}: {BitConverter.ToString(body.ToArray())}");

        /// <summary>RequestLocations (sub 2): Travel → Other Worlds.</summary>
        [ZoneMessageHandler]
        public static void RequestLocations(WorldSession session, TeleportRequestLocations request)
            => Game.World.Travel.RequestLocations(session.Player);

        /// <summary>TeleportRequest (sub 4): the Landscapes window's travel to a landscape.</summary>
        [ZoneMessageHandler]
        public static void Request(WorldSession session, TeleportRequest request)
        {
            if (!request.Truncated)
                Game.World.Travel.Request(session.Player, request.World, request.Zone);
        }

        /// <summary>TeleportToQueuedLocation (sub 6): the travel queue's Accept, for the world channel.</summary>
        [ZoneMessageHandler]
        public static void ToQueuedLocation(WorldSession session, TeleportToQueuedLocation request)
        {
            if (!Game.World.Travel.QueueRequest(session.Player, request))
                Unhandled(TeleportSub.ToQueuedLocation, request.Source);
        }

        /// <summary>TeleportCancelQueue (sub 7): the travel queue's Cancel, for the world channel.</summary>
        [ZoneMessageHandler]
        public static void CancelQueue(WorldSession session, TeleportCancelQueue request)
        {
            if (!Game.World.Travel.QueueRequest(session.Player, request))
                Unhandled(TeleportSub.CancelQueue, request.Source);
        }

        /// <summary>TeleportIntraZoneRequest (sub 8): the game editor's Go To.</summary>
        [ZoneMessageHandler]
        public static void IntraZone(WorldSession session, TeleportIntraZoneRequest request)
        {
            if (!request.Truncated)
                Game.World.Travel.IntraZone(session.Player, new Vector3(request.X, request.Y, request.Z));
        }

        /// <summary>TeleportPlayEffectRequest (sub 9): a teleporter area's effect.</summary>
        [ZoneMessageHandler]
        public static void PlayEffect(WorldSession session, TeleportPlayEffectRequest request)
            => Game.World.Travel.PlayEffect(session.Player, request);

        /// <summary>TeleportManagedRequest (sub 0x0A): a teleporter area's hop.</summary>
        [ZoneMessageHandler]
        public static void Managed(WorldSession session, TeleportManagedRequest request)
            => Game.World.Travel.Managed(session.Player, request);

        /// <summary>RandomUndergroundRequest (sub 0x0B): Travel → An Underground Adventure.</summary>
        [ZoneMessageHandler]
        public static void RandomUnderground(WorldSession session, TeleportRandomUndergroundRequest request)
            => Game.World.Travel.RandomUnderground(session.Player);

        /// <summary>NextUndergroundReply (sub 0x0D): the Lost Crystal's trip accepted.</summary>
        [ZoneMessageHandler]
        public static void NextUndergroundReply(WorldSession session, TeleportNextUndergroundReply request)
        {
            if (!request.Truncated)
                Game.World.Travel.NextUnderground(session.Player, request.Token);
        }

        /// <summary>Every other sub: logged, not answered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Unhandled(message.Sub, message.Body);
    }
}
