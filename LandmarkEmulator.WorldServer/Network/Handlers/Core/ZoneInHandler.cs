// ZoneInHandler.cs: zone entry, by connection phase (the clock sync, ClientIsReady with the end of a re-zone,
// ClientFinishedLoading); split out of MiscHandler (rewrite step H3a), the bodies then moved into
// Game/Sessions/ZoneIn.cs and ClientClock.cs (H3b; docs/refactor-plan.md "Handlers"). All four families are on their
// new-form models since Phase 5 wave D1 (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Zone entry: the client clock (GameTimeSync, Synchronization), <see cref="ClientIsReady"/> (the rest of the
    /// initial world after SendSelf, or the end of a re-zone) and <see cref="ClientFinishedLoading"/>.
    /// </summary>
    public static class ZoneInHandler
    {
        /// <summary>Answers the client's clock sync with the world clock (<see cref="Game.Sessions.ClientClock.GameTimeSync"/>).</summary>
        [ZoneMessageHandler]
        public static void GameTimeSync(WorldSession session, GameTimeSync gameTimeSync)
            => Game.Sessions.ClientClock.GameTimeSync(session.Player, gameTimeSync);

        /// <summary>ClientIsReady: the rest of the zone after SendSelf, or the end of a re-zone (<see cref="Game.Sessions.ZoneIn.ClientIsReady"/>).</summary>
        [ZoneMessageHandler]
        public static void ClientIsReady(WorldSession session, ClientIsReady clientIsReady)
            => Game.Sessions.ZoneIn.ClientIsReady(session.Player);

        /// <summary>ClientFinishedLoading: the client runs (<see cref="Game.Sessions.ZoneIn.ClientFinishedLoading"/>).</summary>
        [ZoneMessageHandler]
        public static void ClientFinishedLoading(WorldSession session, ClientFinishedLoading clientFinishedLoading)
            => Game.Sessions.ZoneIn.ClientFinishedLoading(session.Player);

        /// <summary>
        /// Synchronization (0xC3): the client's clock sync request. Answered with one shared server millisecond clock
        /// (<see cref="Game.Operations.ServerClock"/>) so movement timestamps mean the same on every client.
        /// </summary>
        [ZoneMessageHandler]
        public static void Sychronization(WorldSession session, Synchronization synchronization)
        {
            if (synchronization.IsReply)
                return;

            // One server clock for everyone, so movement timestamps from one client mean the same to the others.
            ulong now = Game.Operations.ServerClock.Milliseconds;
            session.Send(new Synchronization
            {
                ClientSendTime = synchronization.ClientSendTime,
                Time2 = synchronization.Time2,
                ClientTime = synchronization.ClientTime,
                ServerTime = now,
                ServerTime2 = now,
                Time3 = synchronization.ClientTime
            });
        }
    }
}
