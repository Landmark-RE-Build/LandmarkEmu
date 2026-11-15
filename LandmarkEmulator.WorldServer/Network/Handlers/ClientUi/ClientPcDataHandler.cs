// ClientPcDataHandler.cs: the ClientPcData 0xDD handler; split out of MiscHandler unchanged (rewrite step H3a,
// docs/refactor-plan.md "Handlers"). Since Phase 5 wave D2 (lane L12) the family class: subs 1, 2 and 4 on their
// new-form models, every other sub through the fallback (the legacy ClientPcDataRequest's handler before).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ClientPcDataBase 0xDD (u8 sub): bag filters and speech packs. The family class: the subs without a model go to
    /// <see cref="Other"/>; a packet too short for its sub is dropped by the dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.ClientPcData)]
    public static class ClientPcDataHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Sub 4 (<see cref="PlayerFilterUpdate"/>): changes the saved bag filters (<see cref="Game.Items.InventoryFilters"/>;
        /// no reply, the client has none). A body that does not read is only logged.
        /// </summary>
        [ZoneMessageHandler]
        public static void FilterUpdate(WorldSession session, PlayerFilterUpdate update)
        {
            if (update.Truncated)
                Game.Items.InventoryFilters.Unreadable(session.Player, update.Source);
            else
                Game.Items.InventoryFilters.Handle(session.Player, update);
        }

        /// <summary>Sub 1 (<see cref="SetSpeechPack"/>): logged (speech packs are not built yet).</summary>
        [ZoneMessageHandler]
        public static void SpeechPack(WorldSession session, SetSpeechPack request)
            => NotHandled(session, ClientPcDataSub.SetSpeechPack, request.Source.Length);

        /// <summary>Sub 2 (<see cref="GetSpeechPackList"/>): logged (speech packs are not built yet).</summary>
        [ZoneMessageHandler]
        public static void SpeechPackList(WorldSession session, GetSpeechPackList request)
            => NotHandled(session, ClientPcDataSub.GetSpeechPackList, request.Source.Length);

        /// <summary>Every other sub: logged only (as the legacy ClientPcDataRequest's handler did).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message) => NotHandled(session, message.Sub, message.Body.Length);

        /// <summary>The legacy handler's line for a sub the server does not handle (the body's length after the sub).</summary>
        private static void NotHandled(WorldSession session, uint sub, int bodyLength)
            => log.Debug($"{session.Player.CharacterName}: 0xDD sub {sub} ({bodyLength} B) not handled.");
    }
}
