// ClientClock.cs: the client's game-time sync (rewrite step H3b; docs/refactor-plan.md "Handlers"): the last client
// time it reported and the world clock's answer. Moved verbatim from Network/Handlers/Core/ZoneInHandler, which calls it.

namespace LandmarkEmulator.WorldServer.Game.Sessions
{
    /// <summary>GameTimeSync: the client's clock against the world clock (<see cref="Game.World.WorldClock"/>).</summary>
    public static class ClientClock
    {
        public static double LastClientTime;

        /// <summary>Answers the client's clock sync with the world clock (<see cref="Game.World.WorldClock"/>).</summary>
        public static void GameTimeSync(Player session, GameTimeSync gameTimeSync)
        {
            LastClientTime = gameTimeSync.Time;
            session.Send(new GameTimeSync
            {
                Time = Game.World.WorldClock.SyncTime(gameTimeSync.Time),
                CycleSpeed = Game.World.WorldClock.CycleSpeed,
                Paused = false
            });
        }
    }
}
