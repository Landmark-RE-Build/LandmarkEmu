// InstancedGames.Scoring.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// Points: hits and deaths in a round (PvP rules, kill feed), score victories, adventure completion, creature kills and
// side scores.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>
        /// A weapon attack by a player in a running game: another living player of the game (an enemy in team games) is
        /// hit when they are the attack's target, lie on its aim ray, or stand at the swing's aim point. Returns true
        /// if someone was hit (the creature checks are skipped then).
        /// <para>Friendly fire (only with grief awards on, <see cref="Grief.Enabled"/>): in a team game a teammate who is
        /// the attack's target or the first player on its aim ray is hit too — never by the swing's area — and the
        /// damage earns the attacker grief (the client's warnings: "You have been firing on ally forces", Grief.cs),
        /// except in rule sets that score team kills (IgRuleTypes 3; 4 Traitors!, 5 All Scoring), where hitting
        /// teammates is part of the game. A teammate killed so is a team kill (<see cref="Died"/>, event 2) [I].</para>
        /// </summary>
        public static bool Hit(Player attacker, ulong target, (Vector3 Origin, Vector3 Direction)? ray, Vector3 aim,
            uint damage, float range)
        {
            Game game = GameOf(attacker);
            // PvP follows the 0.695 client's hostility rule (FUN_142ea9630): other teams are enemies; in free for all
            // everyone is, when PvPAllowed is set (Rules.PvP, ApplyGeneral).
            if (game == null || game.State != StateRunning || Health.IsDead(attacker) || !game.Rules.PvP)
                return false;
            Participant me = game.Find(attacker);
            List<Participant> enemies, allies;
            bool friendlyFire = Grief.Enabled && game.Rules.TeamCount > 0;
            lock (sync)
            {
                var others = game.Players.Where(p => p != me && p.RespawnAt == null && !p.Arriving && !Health.IsDead(p.Session)
                    && p.Session.ZoneId == attacker.ZoneId).ToList();
                enemies = others.Where(p => game.Rules.TeamCount == 0 || p.Team != me.Team).ToList();
                allies = friendlyFire ? others.Where(p => p.Team == me.Team).ToList() : new List<Participant>();
            }
            // Aimed hits (target, ray) can land on a teammate under friendly fire; the swing's area only on enemies.
            List<Participant> aimable = allies.Count > 0 ? enemies.Concat(allies).ToList() : enemies;
            Participant victim = null;
            if (target != 0)
                victim = aimable.FirstOrDefault(p => p.Session.PlayerGuid == target
                    && Vector3.Distance(p.Session.Position, attacker.Position) <= range);
            if (victim == null && ray is var (origin, direction))
            {
                float best = float.MaxValue;
                foreach (Participant p in aimable)
                {
                    Vector3 centre = p.Session.Position + new Vector3(0f, 1f, 0f);
                    float t = Vector3.Dot(centre - origin, direction);
                    if (t <= 0 || t > range + 10f)
                        continue;
                    if (Vector3.Distance(origin + direction * t, centre) <= 1.2f && t < best)
                    {
                        best = t;
                        victim = p;
                    }
                }
            }
            if (victim == null)
                victim = enemies.Where(p => Geometry.Flat(p.Session.Position, attacker.Position) <= 3.5f || Geometry.Flat(p.Session.Position, aim) <= 2f)
                    .OrderBy(p => Geometry.Flat(p.Session.Position, aim)).FirstOrDefault();
            if (victim == null)
                return false;
            Health.Damage(victim.Session, damage, attacker);
            if (allies.Contains(victim) && !game.Rules.RuleRows.Any(r => r.Type == Grief.TeamKillRuleType))
                Grief.AllyDamage(attacker, victim.Session, damage);
            // Floating damage numbers for both players (CombatResourceEvent, as for creature hits).
            Creatures.SendCombatEvent(attacker, attacker.PlayerGuid, victim.Session.PlayerGuid, damage);
            Creatures.SendCombatEvent(victim.Session, attacker.PlayerGuid, victim.Session.PlayerGuid, damage);
            return true;
        }

        /// <summary>
        /// A player died (Health.Damage). In a running game the death scores and the player respawns at a spawn point
        /// after the respawn delay; returns true then, so no death window is shown.
        /// </summary>
        public static bool Died(Player victim, Player killer)
        {
            Game game = GameOf(victim);
            if (game == null || game.State != StateRunning)
                return false;
            Participant dead = game.Find(victim);
            Participant by = killer != null && killer != victim ? game.Find(killer) : null;
            uint kind;
            lock (sync)
            {
                dead.Deaths++;
                dead.RespawnAt = GameClock.UtcNow.AddSeconds(game.Rules.RespawnDelaySeconds);
                if (by != null && (game.Rules.TeamCount == 0 || by.Team != dead.Team))
                {
                    kind = EventEnemyKill;
                    by.Kills++;
                    by.Score += game.Rules.PointsPerKill;
                    dead.Score += game.Rules.PenaltyPerDeath;
                    if (game.Rules.TeamCount > 0)
                        game.TeamScores[by.Team] += game.Rules.PointsPerKill;
                }
                else if (by != null)
                    kind = EventTeamKill;
                else
                {
                    kind = killer == victim ? EventSelfKill : EventEnvironmentKill;
                    dead.Score += kind == EventSelfKill ? game.Rules.SelfKillPenalty : game.Rules.EnvironmentPenalty;
                }
            }
            SendEvent(game, kind, by, dead);
            SendScoreboard(game);
            Chat.System(victim, $"You were {(by != null ? $"defeated by {by.Session.CharacterName}" : "defeated")}. Respawning in {game.Rules.RespawnDelaySeconds} seconds.");
            if (by != null)
                Chat.System(by.Session, $"You defeated {victim.CharacterName}.");
            log.Info($"{Title(game)}: {victim.CharacterName} died ({(by != null ? $"killed by {by.Session.CharacterName}" : "no killer")}).");
            CheckScoreVictory(game, GameClock.UtcNow);
            return true;
        }

        /// <summary>
        /// Ends a running round whose score reached a victory condition: Player Score Victory (rule type 8, Point Limit:
        /// "Team wins when one character reaches score" — in a team game the player's team wins) or Team Score Victory
        /// (rule type 9, Team Point Limit). True if the round ended.
        /// </summary>
        private static bool CheckScoreVictory(Game game, DateTime now)
        {
            if (game.State != StateRunning)
                return false;
            Participant top;
            int? team = null;
            lock (sync)
            {
                top = game.Rules.PointLimit > 0
                    ? game.Players.Where(p => p.Score >= game.Rules.PointLimit).OrderByDescending(p => p.Score).FirstOrDefault() : null;
                if (top == null && game.Rules.TeamCount > 0 && game.Rules.TeamPointLimit > 0)
                {
                    int best = game.TeamScores.Max();
                    if (best >= game.Rules.TeamPointLimit)
                        team = Array.IndexOf(game.TeamScores, best);
                }
            }
            if (top == null && team == null)
                return false;
            if (top != null)
                EndRound(game, now, "point limit reached", game.Rules.TeamCount > 0 ? top.Team : null, game.Rules.TeamCount > 0 ? null : top);
            else
                EndRound(game, now, "team point limit reached", team);
            return true;
        }

        /// <summary>
        /// The Adventure on a site was completed ("...Give reward and teleport to a Chaos Cavern." on its Game Table): the
        /// round ends with everyone in it winning. (The Chaos Cavern trip isn't made.)
        /// </summary>
        public static void CompleteAdventure(ulong claimId)
        {
            Game game = GameOn(claimId);
            if (game == null || game.State != StateRunning || game.Rules.Id != AdventureRuleSet)
                return;
            lock (sync)
                foreach (Participant p in game.Players)
                {
                    int points = game.Rules.PointLimit > 0 ? game.Rules.PointLimit : 10;
                    p.Score += points;
                    if (game.Rules.TeamCount > 0 && p.Team < game.TeamScores.Length)
                        game.TeamScores[p.Team] += points;
                }
            game.ToCavern = true;
            EndRound(game, GameClock.UtcNow, "adventure complete");
        }

        /// <summary>
        /// A player killed a creature: in a running game with Score On Enemy Kill (rule type 2) it scores Points Per Kill
        /// for the player and their team (kills of players or NPCs score only with the Score on Enemy Kill setting, 29
        /// Sep 2016). Whether a creature of the killer's own side would count is not
        /// known (story creatures have no game team here).
        /// </summary>
        public static void CreatureKilled(Player killer)
        {
            Game game = killer == null ? null : GameOf(killer);
            Participant p = game?.Find(killer);
            if (p == null || game.State != StateRunning || !game.Rules.KillScoring)
                return;
            lock (sync)
            {
                p.Kills++;
                p.Score += game.Rules.PointsPerKill;
                if (game.Rules.TeamCount > 0 && p.Team < game.TeamScores.Length)
                    game.TeamScores[p.Team] += game.Rules.PointsPerKill;
            }
            SendScoreboard(game);
            CheckScoreVictory(game, GameClock.UtcNow);
        }

        /// <summary>Points for a side: the team's score (and its players'), or the free-for-all player's.</summary>
        private static void AddSideScore(Game game, int side, int points)
        {
            if (points == 0)
                return;
            if (game.Rules.TeamCount > 0)
            {
                if (side >= 0 && side < game.TeamScores.Length)
                    game.TeamScores[side] += points;
            }
            else if (game.Players.FirstOrDefault(p => p.Slot == side) is Participant p)
                p.Score += points;
        }
    }
}
