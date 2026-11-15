// FirstTimeEventHandler.cs: the FirstTimeEvent 0x6D handlers, one per client message (rewrite Phase 4 lane L4, the
// per-family recipe in docs/packets/recipe.md; split out of MiscHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// FirstTimeEventBase 0x6D (u8 sub): first-time help events (<see cref="Game.Progression.FirstTimeEvents"/>). The
    /// family class: the subs without a model go to <see cref="Other"/>, which logs them as the old switch's default did
    /// (nothing is answered). A request too short for its field reads as <see cref="ZoneMessage.Truncated"/> and is
    /// logged the same way.
    /// </summary>
    [ZoneFamily(ZoneBase.FirstTimeEvent)]
    public static class FirstTimeEventHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>A request the server does not act on: the debug line the old switch's default wrote.</summary>
        private static void Unhandled(uint sub, ReadOnlyMemory<byte> body)
            => log.Debug($"First-time event request 0x{sub:X2}: {BitConverter.ToString(body.ToArray())}");

        /// <summary>TriggerRequest (sub 1): show the event once.</summary>
        [ZoneMessageHandler]
        public static void TriggerRequest(WorldSession session, FirstTimeEventTriggerRequest request)
        {
            if (request.Truncated)
                Unhandled(FirstTimeEventSub.TriggerRequest, request.Source);
            else
                Game.Progression.FirstTimeEvents.Trigger(session.Player, request.Event);
        }

        /// <summary>ClearRequest (sub 3, debug): forget one event or all.</summary>
        [ZoneMessageHandler]
        public static void ClearRequest(WorldSession session, FirstTimeEventClearRequest request)
        {
            if (request.Truncated)
                Unhandled(FirstTimeEventSub.ClearRequest, request.Source);
            else
                Game.Progression.FirstTimeEvents.Clear(session.Player, request.Event);
        }

        /// <summary>EnablePacket (sub 4, debug): first-time events on or off.</summary>
        [ZoneMessageHandler]
        public static void Enable(WorldSession session, FirstTimeEventEnable request)
        {
            if (request.Truncated)
                Unhandled(FirstTimeEventSub.Enable, request.Source);
            else
                Game.Progression.FirstTimeEvents.Enable(session.Player, request.Enabled);
        }

        /// <summary>Every other sub: logged, not answered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Unhandled(message.Sub, message.Body);
    }
}
