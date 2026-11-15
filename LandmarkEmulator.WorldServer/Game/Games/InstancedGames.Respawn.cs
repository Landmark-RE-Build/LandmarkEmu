// InstancedGames.Respawn.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// Respawning: the player's respawn request, moving players to spawn points (a re-zone) and syncing them once the client
// has arrived.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>RespawnInstancedGame: back now if the delay is over.</summary>
        private static void RequestedRespawn(Player session)
        {
            Game game = GameOf(session);
            Participant player = game?.Find(session);
            if (player?.RespawnAt is DateTime at && at <= GameClock.UtcNow)
                Respawn(game, player);
        }

        /// <summary>
        /// Back into the round at a spawn point. The move comes first and the revive (hit points) only after the client
        /// has finished the re-zone: both in one burst sometimes hung the client for good in QuerySimpleVisibility
        /// (FUN_144009a40, its visibility list looping), 2 of ~8 respawns on 2026-10-11, while plain re-zones never did.
        /// </summary>
        private static void Respawn(Game game, Participant player)
        {
            player.RespawnAt = null;
            // Already on the chosen spawn point there is no move (no re-zone, so no "arrived at a spawn point" later):
            // the player is revived where they stand, and the log says which happened.
            bool moving = MoveToSpawn(game, player, start: false);
            if (!moving && (Health.IsDead(player.Session) || Health.Current(player.Session) < Health.Max(player.Session)))
                Health.Revive(player.Session);
            log.Info($"{Title(game)}: {player.Session.CharacterName} respawned{(moving ? "" : " in place")}.");
        }

        /// <summary>Returns true when the player is being moved (a re-zone is under way).</summary>
        private static bool MoveToSpawn(Game game, Participant player, bool start)
        {
            if (!SpawnTeleports)
                return false;
            // Joining while the round hasn't begun: a player already on the site stays where they are (every move is a
            // short re-zone with a loading screen).
            if (start && Claims.ClaimAt(player.Session.ZoneId, player.Session.Position) == game.ClaimId)
                return false;
            var spawns = Props.PlacedOf(game.Zone, spawnProps)
                .Where(s => Claims.ClaimAt(game.Zone, s.Position) == game.ClaimId).ToList();
            var choice = spawns;
            if (game.Rules.TeamCount > 0)
            {
                uint teamProp = teamSpawnProps[Math.Clamp(player.Team, 0, teamSpawnProps.Length - 1)];
                if (spawns.Any(s => s.PropId == teamProp))
                    choice = spawns.Where(s => s.PropId == teamProp).ToList();
            }
            else if (spawns.Any(s => s.PropId == SpawnLocationProp))
                choice = spawns.Where(s => s.PropId == SpawnLocationProp).ToList();
            Vector3 at;
            if (choice.Count > 0)
            {
                // The spawn point farthest from the other players.
                var others = game.Players.Where(p => p != player).Select(p => p.Session.Position).ToList();
                at = choice.Select(s => s.Position)
                    .OrderByDescending(pos => others.Count == 0 ? GameRandom.Shared.NextSingle() : others.Min(o => Vector3.Distance(o, pos)))
                    .First();
            }
            else
            {
                float angle = GameRandom.Shared.NextSingle() * MathF.Tau;
                at = game.Position + new Vector3(MathF.Cos(angle), 0f, MathF.Sin(angle)) * (3f + GameRandom.Shared.NextSingle() * 5f);
            }
            if (player.Session.ZoneId != game.Zone)
                return false;
            // Already standing on that spawn point: no move (each one is a re-zone with a loading screen).
            if (Geometry.Flat(player.Session.Position, at) < 1.5f)
                return false;
            Teleport.To(player.Session, at + new Vector3(0f, 0.5f, 0f));
            player.Arriving = true;
            player.ArrivedAt = null;
            return true;
        }

        /// <summary>
        /// Players whose spawn re-zone has finished (the client's ClientIsReady cleared the session's re-zone target)
        /// get, a second later, what was held back: revive, game state, HUD, team list and scoreboard. Any of those in
        /// the same burst as the re-zone could hang the client for good in QuerySimpleVisibility (FUN_144009a40: its
        /// visibility list loops), seen on 2026-10-11 for hit points (1 in 4 respawns) and for the start-of-round state
        /// (2 in 3 starts), while plain re-zones never hung (0 in 8).
        /// </summary>
        private static void SyncArrived(Game game, DateTime now)
        {
            List<Participant> ready = new();
            lock (sync)
                foreach (Participant p in game.Players.Where(p => p.Arriving))
                {
                    if (p.Session.RezoneTarget != null)
                        continue;
                    p.ArrivedAt ??= now;
                    if (now - p.ArrivedAt.Value >= ArrivalGrace)
                    {
                        p.Arriving = false;
                        ready.Add(p);
                    }
                }
            if (ready.Count == 0)
                return;
            foreach (Participant p in ready)
            {
                if (game.State == StateRunning && (Health.IsDead(p.Session) || Health.Current(p.Session) < Health.Max(p.Session)))
                    Health.Revive(p.Session);
                SendState(p.Session, game);
                Claims.SendGameInfoTo(p.Session, game.ClaimId);
                log.Info($"{Title(game)}: {p.Session.CharacterName} arrived at a spawn point (state {game.State}, {Health.Current(p.Session)} hp).");
            }
            SendTeamMembers(game);
            // Scoreboard before HUD (the client's own team, manager +0xa0, comes from the scoreboard: FUN_1434e4a40).
            if (!SendScoreboard(game))
                foreach (Participant p in ready)
                    SendHud(p.Session, game);
        }
    }
}
