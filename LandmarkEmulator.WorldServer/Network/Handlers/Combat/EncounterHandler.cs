// EncounterHandler.cs: the Encounter 0x2C handlers; split out of InteractionHandler unchanged (rewrite step H3a,
// docs/refactor-plan.md "Handlers"), on the family's models since rewrite Phase 4 lane L9 (docs/packets/recipe.md),
// handing the models to the world channel's typed members since rewrite Phase 5 wave D2.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// EncounterBase 0x2C (u16 sub): encounters, through the world-channel back end. All of the client's encounter
    /// requests come on the World channel (docs/encounters.md): the world-channel back end runs the encounter lifecycle
    /// (<see cref="Game.WorldChannel.IWorldChannelService"/>'s EncounterRequest, which takes the model the dispatcher read:
    /// in process each model goes to its typed entry of <see cref="Encounters"/>). The family class: the subs without a
    /// model go to <see cref="Other"/>, which hands the <see cref="SubMessage"/> on as before (in process to
    /// Encounters.Handle(Player, SubMessage), which logs it).
    /// </summary>
    [ZoneFamily(ZoneBase.Encounter)]
    public static class EncounterHandler
    {
        /// <summary>RequestEntrance (sub 0x6C).</summary>
        [ZoneMessageHandler]
        public static void RequestEntrance(WorldSession session, EncounterRequestEntrance request)
            => Channel.EncounterRequest(session.Player, request);

        /// <summary>RequestExit (sub 0x6D).</summary>
        [ZoneMessageHandler]
        public static void RequestExit(WorldSession session, EncounterRequestExit request)
            => Channel.EncounterRequest(session.Player, request);

        /// <summary>CancelPending (sub 0x7C).</summary>
        [ZoneMessageHandler]
        public static void CancelPending(WorldSession session, EncounterCancelPending request)
            => Channel.EncounterRequest(session.Player, request);

        /// <summary>InvitationResponse (sub 0x67).</summary>
        [ZoneMessageHandler]
        public static void InvitationResponse(WorldSession session, EncounterInvitationResponse response)
            => Channel.EncounterRequest(session.Player, response);

        /// <summary>DuelInvitationResponse (sub 0x69).</summary>
        [ZoneMessageHandler]
        public static void DuelInvitationResponse(WorldSession session, EncounterDuelInvitationResponse response)
            => Channel.EncounterRequest(session.Player, response);

        /// <summary>Every other sub: handed on as before (the back end logs it, or warns about a short header).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Channel.EncounterRequest(session.Player, message);

        /// <summary>The world-channel back end (lane L1b's seam), read at each request.</summary>
        private static Game.WorldChannel.IWorldChannelService Channel => Game.WorldChannel.WorldChannelServices.WorldChannel;
    }
}
