// UiHandler.cs: the Ui 0x32 handler; split out of MiscHandler unchanged (rewrite step H3a, docs/refactor-plan.md
// "Handlers"). Sub 0x17 moved onto its new-form model in Phase 4 lane L12 (docs/packets/recipe.md); the legacy UiRequest of
// the other subs is retired since Phase 5 wave D1 (the family class's fallback counts and logs them).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// UiBase 0x32 (u8 sub): UI events the client reports. The family class: the subs without a model go to
    /// <see cref="Other"/>; a packet too short for its sub is dropped by the dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.Ui)]
    public static class UiHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Sub 0x17 (<see cref="UiEventTriggered"/>): goal progress, the store's sign-in and first-time help. A body too
        /// short for the event id does nothing, as before.
        /// </summary>
        [ZoneMessageHandler]
        public static void EventTriggered(WorldSession session, UiEventTriggered request)
        {
            if (request.Truncated)
                return;
            uint uiEvent = request.EventId;
            Game.Progression.Achievements.UiEvent(session.Player, uiEvent);
            Game.WorldChannel.WorldChannelServices.Commerce.UiEvent(session.Player, uiEvent);
            Game.Progression.FirstTimeEvents.UiEvent(session.Player, uiEvent);
        }

        /// <summary>Every other sub: counted unanswered and logged (as the legacy UiRequest's handler did).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            Network.OpcodeStats.Unanswered("UI", (byte)message.Sub);
            log.Debug($"Unhandled UI request 0x{(byte)message.Sub:X2}: {BitConverter.ToString(message.Body.ToArray())}");
        }
    }
}
