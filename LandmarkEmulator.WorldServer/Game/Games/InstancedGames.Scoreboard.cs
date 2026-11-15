// InstancedGames.Scoreboard.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// The scoreboard (during and at the end of a round), the team member lists and the kill feed events.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        private static void SendScoreboardTo(Player session, Game game)
        {
            session.Send(BuildScoreboard(game));
        }

        /// <summary>
        /// The scoreboard to every player in place and every observer, then the HUD to everyone if the score bars
        /// changed (the scoreboard goes first: it tells the client its team, which the HUD's own bar needs). True if
        /// the HUD went out.
        /// </summary>
        private static bool SendScoreboard(Game game, bool final = false)
        {
            InstancedGameScoreboard message = BuildScoreboard(game, final);
            List<Participant> receivers;
            lock (sync)
                receivers = game.Players.Where(p => !p.Arriving).ToList();
            receivers.Select(p => p.Session).Concat(Watchers(game)).SendToAll(message);
            return RefreshBars(game);
        }

        /// <summary>
        /// The scoreboard body. Team list: free for all sends one team (id 0, the handler's "one team" = free for all);
        /// team games send the client's empty slot 0 and then team t as id / index t + 1 (<see cref="ClientSide"/>):
        /// FUN_1434e4a40 makes team rows of indexes 1.. only, marks the row whose index equals the result IsWinner, and
        /// groups players by their team (TeamId), which also becomes the client's own team (manager +0xa0, set once
        /// from the entry with the local guid when a player column is named "Score"). Result +0xc0: -1 none (round on),
        /// the winning team's index, 0 = a draw in team games, game over / the best "Score" player in free for all.
        /// The trailing bool selects the handler's path: false only updates rows it already has (players by guid:
        /// Param values; teams by index: IsWinner, TeamScore), true clears and rebuilds the header, banner
        /// (ScoreboardBanner, which the state-7 OpenEndGameScoreboard reads), team rows (+ Joinable) and player rows.
        /// Every scoreboard here is complete, so it is always true (with false the client never had any rows).
        /// </summary>
        private static InstancedGameScoreboard BuildScoreboard(Game game, bool final = false)
        {
            List<Participant> players;
            lock (sync)
                players = game.Players.ToList();
            var message = new InstancedGameScoreboard();
            bool teamGame = game.Rules.TeamCount > 0;
            if (teamGame)
            {
                // Slot 0 ("FFA Team"), never a row in team games.
                message.Teams.Add(new InstancedGameScoreboardTeam { Id = 0, NameId = 0, Name = "", Values = new() { 0d }, Unknown = false });
                for (int t = 0; t < game.Rules.TeamCount; t++)
                    message.Teams.Add(new InstancedGameScoreboardTeam
                    {
                        Id = (uint)ClientSide(game, t), NameId = 0, Name = TeamName(game, t),
                        Values = new() { (double)game.TeamScores.ElementAtOrDefault(t) }, Unknown = false
                    });
            }
            else
                message.Teams.Add(new InstancedGameScoreboardTeam
                {
                    Id = 0, NameId = 0, Name = "Players", Values = new() { (double)players.Sum(p => p.Kills) }, Unknown = false
                });
            foreach (Participant p in players)
                message.Players.Add(new InstancedGameScoreboardPlayer
                {
                    Team = (uint)(teamGame ? ClientSide(game, p.Team) : 0), Guid = p.Session.PlayerGuid, NameId = 0,
                    Name = p.Session.CharacterName ?? "", Values = new() { (double)p.Score, (double)p.Kills, (double)p.Deaths },
                    Unknown = false
                });
            message.TeamColumns.Add("Score");
            // Player columns (Param1..3); "Score" also gives the client its team.
            message.PlayerColumns.AddRange(new[] { "Score", "Kills", "Deaths" });
            // Result (+0xc0; banner "InstancedGames.VictoryMessage" with the winning team's name, DrawMessage, or in free
            // for all the best "Score" player / GameOverMessage; colour = palette[result]).
            bool over = final || game.State == StateVictory || game.State == StateFinishing;
            message.Result = !over ? -1 : teamGame && game.WinnerTeam >= 0 ? ClientSide(game, game.WinnerTeam) : 0;
            message.Rebuild = true;                     // rebuild (see above)
            return message;
        }

        /// <summary>
        /// TeamMembers sub 0x15 (0.589 0x14; reader 0.589 FUN_14342bf40, 0.695 FUN_1434dc380 → FUN_1434d7e10;
        /// handler 0.589 FUN_1434390e0, 0.695 FUN_1434e97c0): {u64 guid (+0x00), u32 (+0x08), string name (+0x10), u32
        /// team (+0x28)}, kept in a map by guid (manager +0x2b8). Team is the client's number (<see cref="ClientSide"/>):
        /// 0 = free for all, teams from 1, -1 = none (the local player's entry with a team != -1 ends observer mode).
        /// The client reads +0x28 for: hostility FUN_142ea9630 (team 0 → everyone is an enemy if the game setting
        /// InstancedGames_PvPAllowed is set, FUN_1434ec610; else enemies = a different team), friendliness
        /// FUN_142ea8f90 (team 0 → the normal rules; else the same team), the team colour FUN_1434e7280 /
        /// FUN_1434e7380 / FUN_1434f2c10 (palette index: 0 AF7FAF, 1 0034f8, 2 ff0000, 3 D4AB1F, 4 00cc00, as the HUD
        /// and scoreboard) and the walk-on window FUN_142dc9660 (-1 = not on a team). Sending the server's 0-based
        /// team made the first team "free for all" (hostile to its own players or to nobody) while the second saw it
        /// as the enemy, so team games send team + 1 like the scoreboard.
        /// </summary>
        private static void SendTeamMembers(Game game)
        {
            List<Participant> players;
            lock (sync)
                players = game.Players.ToList();
            var message = new InstancedGameTeamMembers
            {
                Members = players.Select(p => new InstancedGameTeamMember
                {
                    Guid = p.Session.PlayerGuid, Unknown8 = ClientSide(game, p.Team), Name = p.Session.CharacterName ?? "",
                    Team = ClientSide(game, p.Team)
                }).ToList()
            };
            players.Where(p => !p.Arriving).Select(p => p.Session).SendToAll(message);
        }

        /// <summary>
        /// Event sub 7 (reader FUN_143427430, handler FUN_143437440; 0.695 FUN_1434d6eb0, FUN_1434e7900): u32 type (1
        /// enemy kill, 2 team kill, 3 self kill, 4 environment kill, 7 flag taken, 8 flag captured, 9 control point
        /// taken), u32 team (+0x1c), u32 other team (+0x20, -1 none), u64 actor, u64 other actor, u32 text id. The
        /// client adds a kill feed line and plays its sound. The teams are the client's numbers (<see cref="ClientSide"/>):
        /// FUN_1434e7900 names them sourceTeam / targetTeam through FUN_1434e7570 (InstancedGame.Teams.DefaultName_&lt;id&gt;)
        /// and colours them sourceColor / targetColor = palette[id % 11] (-1 FFFFFF), the same table as the HUD bars.
        /// </summary>
        private static void SendEvent(Game game, uint kind, Participant by, Participant victim)
        {
            var message = new InstancedGameEvent
            {
                Type = kind,
                Team = by != null ? ClientSide(game, by.Team) : -1,
                OtherTeam = ClientSide(game, victim.Team),
                Actor = by?.Session.PlayerGuid ?? 0ul,
                OtherActor = victim.Session.PlayerGuid,
                TargetName = victim.Session.CharacterName ?? "",
                SourceName = by?.Session.CharacterName ?? ""
            };
            // Watchers too: in observer mode the 0.695 client switches to its observing HUD (game state 9), which loads the
            // kill-feed and status-feed widgets and shows every Event it gets (trace/0695/phaseE3-ui.md F1).
            game.Players.Select(p => p.Session).Concat(Watchers(game)).Distinct().ToList()
                .SendToAll(message);
        }
    }
}
