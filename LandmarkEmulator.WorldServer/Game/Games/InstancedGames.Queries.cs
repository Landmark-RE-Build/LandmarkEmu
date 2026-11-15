// InstancedGames.Queries.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// Lookups: the game on a build site, the game a player is in or stands at, a game by its table's guid, and whether a
// player is in a running round.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>Does the site have a game object (refuses deleting it: Claims.Error.AttemptToDeleteClaimWithActiveInstancedGame)?</summary>
        public static bool HasGame(ulong claimId) => GameOn(claimId) != null;

        private static Game GameOn(ulong claimId)
        {
            lock (sync)
                return gamesByClaim.TryGetValue(claimId, out Game game) ? game : null;
        }

        private static Game GameOf(Player session)
        {
            lock (sync)
                return gamesByClaim.Values.FirstOrDefault(g => g.Find(session) != null);
        }

        /// <summary>The game of the site the player stands on.</summary>
        private static Game GameAt(Player session)
            => Claims.ClaimAt(session.ZoneId, session.Position) is ulong claim ? GameOn(claim) : null;

        private static Game GameByGuid(ulong guid)
        {
            lock (sync)
                return gamesByClaim.Values.FirstOrDefault(g => g.Guid == guid);
        }

        /// <summary>Is the player in a site game whose round is on?</summary>
        public static bool InRunningGame(Player session) => GameOf(session)?.State == StateRunning;
    }
}
