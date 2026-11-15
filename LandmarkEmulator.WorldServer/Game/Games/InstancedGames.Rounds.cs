// InstancedGames.Rounds.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// A game's rounds: following the placed Game Tables, the countdown, starting and ending a round, the winner banner,
// scores reset, state changes, and the dev commands that start, score, end and describe a game.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>One game per build site: the first Game Table on it. Tables picked up end their game.</summary>
        private static void SyncWithProps()
        {
            var tables = Props.PlacedAll(placementProps.Keys.ToHashSet()).OrderBy(t => t.Guid).ToList();
            var wanted = new Dictionary<ulong, (ulong Guid, uint PropId, uint Zone, Vector3 Position, string Name)>();
            foreach (var table in tables)
                if (Claims.ClaimAt(table.Zone, table.Position) is ulong claim && !wanted.ContainsKey(claim))
                    wanted[claim] = table;

            var changed = new List<ulong>();
            var ended = new List<Game>();
            lock (sync)
            {
                foreach ((ulong claim, Game game) in gamesByClaim.ToList())
                    if (!wanted.TryGetValue(claim, out var table) || table.Guid != game.Guid)
                    {
                        gamesByClaim.Remove(claim);
                        ended.Add(game);
                        changed.Add(claim);
                    }
                foreach ((ulong claim, var table) in wanted)
                {
                    if (gamesByClaim.TryGetValue(claim, out Game existing))
                    {
                        if (existing.CustomName != table.Name)
                        {
                            existing.CustomName = table.Name;
                            changed.Add(claim);
                        }
                        continue;
                    }
                    if (!rules.TryGetValue(placementProps[table.PropId], out Rules set))
                        continue;
                    var created = new Game
                    {
                        Guid = table.Guid,
                        PropId = table.PropId,
                        ClaimId = claim,
                        Zone = table.Zone,
                        Position = table.Position,
                        CustomName = table.Name,
                        Rules = set,
                        Disabled = PropSettings.TryGetSaved(table.Guid, DisabledKey, out float off) && off != 0
                    };
                    // The table's own settings (teams, players, rules) from the start: the walk-on window and the
                    // Game Finder show them before any round.
                    created.Rules = RulesFor(created);
                    created.TeamScores = new int[Math.Max(1, created.Rules.TeamCount)];
                    gamesByClaim[claim] = created;
                    changed.Add(claim);
                    log.Info($"Site {claim} hosts a {set.Name} game (table 0x{table.Guid:X}, {created.Rules.TeamCount} team(s)).");
                }
            }
            foreach (Game game in ended)
            {
                List<Player> editors, watching;
                lock (sync)
                {
                    editors = game.Editors.ToList();
                    watching = game.Observers.ToList();
                    game.Observers.Clear();
                }
                foreach (Player editor in editors)
                    SendRecipe(editor, null, false);
                foreach (Participant player in game.Players.ToList())
                    RemovePlayer(game, player, "the game table was removed");
                // Observers of a game that is gone: out of observer mode (they kept the dialog, chat channel 0x11 and
                // the observer camera before, L176).
                foreach (Player observer in watching.Where(o => !o.Disconnected))
                    EndObservation(observer, game);
                log.Info($"The {game.Rules.Name} game on site {game.ClaimId} ended (table gone).");
            }
            foreach (ulong claim in changed.Distinct())
                Claims.SendGameInfo(claim);
        }

        private static void BeginCountdown(Game game, DateTime now)
        {
            game.StateEnds = now.AddMilliseconds(game.Rules.CountdownMs);
            SetState(game, StateWaitingForReady);
            Broadcast(game, $"{Title(game)} starts in {game.Rules.CountdownMs / 1000} seconds.");
        }

        /// <summary>Dev "gamestart": skips the wait for players and the countdown.</summary>
        public static void DevStart(Player session)
        {
            Game game = GameOf(session) ?? GameAt(session);
            if (game == null)
            {
                Chat.System(session, "No site game here.");
                return;
            }
            StartRound(game, GameClock.UtcNow);
        }

        /// <summary>
        /// Dev "gamescore n": adds points to the player (and their team) the way a Score Node's "...Add points to the
        /// triggering Luminary's score." does (<see cref="GrantPlayerPoints"/>: point-grant chat line, scoreboard, victory
        /// check).
        /// </summary>
        public static void DevScore(Player session, int points)
        {
            Game game = GameOf(session);
            Participant player = game?.Find(session);
            if (player == null)
                return;
            GrantPlayerPoints(game, player, points, 0);
        }

        /// <summary>Dev "gameend": ends the round now.</summary>
        public static void DevEnd(Player session)
        {
            Game game = GameOf(session) ?? GameAt(session);
            if (game != null && game.State == StateRunning)
                EndRound(game, GameClock.UtcNow, "ended by a developer");
        }

        private static void StartRound(Game game, DateTime now)
        {
            // The table's settings (its settings window) apply from this round on.
            game.Rules = RulesFor(game);
            FitTeams(game);
            ResetScores(game);
            game.RoundEnds = game.Rules.HasTimeLimit ? now.AddSeconds(game.Rules.TimeLimitSeconds) : DateTime.MaxValue;
            if (game.Rules.ZoneControl)
                SetUpControlPoints(game, now);
            // Moves first: the players being moved get the new state once they have arrived (SyncArrived).
            List<Participant> players;
            lock (sync)
                players = game.Players.ToList();
            foreach (Participant player in players)
            {
                WorldChannelServices.WorldChannel.TradePartyMoved(player.Session, intoGame: true);
                Respawn(game, player);
            }
            SetState(game, StateRunning);
            // An Adventure table (the 0.695 Game Table) plays the site's story from the start for each round: Links
            // (Score / Victory Nodes, Control Point "Attempt to control") run only in Play Mode (storytools-695.md §6.5).
            if (PlaysStory(game) && Claims.Get(game.ClaimId) is ClaimModel site)
            {
                game.WasPlaying = Claims.IsPlaying(game.ClaimId);
                Claims.ApplyMode(site, play: true, restart: true);
            }
            // The table's "On Game Started" Links, on the story that has just (re)started; no triggering character [I].
            RaiseTableEvent(game, GameStartedEvent, null);
            SendScoreboard(game);
            Broadcast(game, $"{Title(game)} has begun! " + (game.Rules.PointLimit > 0 ? $"First to {game.Rules.PointLimit} points wins."
                : game.Rules.TeamPointLimit > 0 ? $"First team to {game.Rules.TeamPointLimit} points wins." : ""));
            log.Info($"{Title(game)} on site {game.ClaimId} started with {players.Count} player(s) ({(game.Rules.HasTimeLimit ? game.Rules.TimeLimitSeconds + " s" : "no time limit")}, "
                + $"point limit {game.Rules.PointLimit}/{game.Rules.TeamPointLimit}, respawn {game.Rules.RespawnDelaySeconds} s, teams {game.Rules.TeamCount}, PvP {game.Rules.PvP}).");
        }

        /// <summary>
        /// Ends the round. The winner is the best team / player by score, unless the caller names one: a Victory Node's
        /// "...Declare Victory for Team n / the Triggering Team." (<paramref name="forcedTeam"/>, <paramref
        /// name="forcedPlayer"/> in free for all) or a player reaching Player Score Victory's Point Limit in a team game
        /// (rule type 8: "Team wins when one character reaches score") — their team. The banner shows the team's
        /// Victory Message setting (InstancedGames_VictoryMessageTeam&lt;n&gt;, which the 0.695 scoreboard handler
        /// FUN_1434e4a40 also reads itself) when the table has one.
        /// </summary>
        private static void EndRound(Game game, DateTime now, string why, int? forcedTeam = null, Participant forcedPlayer = null)
        {
            // From inside a story Link chain (a Victory / Score Node): on the next tick, so the Adventure table's Play
            // Mode switch (StoryTools.PlayModeChanged) doesn't stop the site's story under the chain that is running.
            if (inStoryChain)
            {
                lock (sync)
                    deferred.Add(() =>
                    {
                        if (game.State == StateRunning)
                            EndRound(game, GameClock.UtcNow, why, forcedTeam, forcedPlayer);
                    });
                return;
            }
            string winner;
            lock (sync)
            {
                if (game.Rules.TeamCount > 0)
                {
                    int best = game.TeamScores.Max();
                    var top = Enumerable.Range(0, game.TeamScores.Length).Where(t => game.TeamScores[t] == best).ToList();
                    game.WinnerTeam = forcedTeam is int ft && ft >= 0 && ft < game.Rules.TeamCount ? ft : top.Count == 1 ? top[0] : -1;
                    winner = game.WinnerTeam >= 0 ? $"{TeamName(game, game.WinnerTeam)} wins" : "It's a draw";
                    string message = game.WinnerTeam >= 0 ? game.Rules.VictoryMessages.ElementAtOrDefault(game.WinnerTeam) : null;
                    game.BannerText = game.WinnerTeam < 0 ? "Draw!" : !string.IsNullOrWhiteSpace(message) ? message : $"{TeamName(game, game.WinnerTeam)} Wins!";
                }
                else
                {
                    Participant best = forcedPlayer != null && game.Players.Contains(forcedPlayer) ? forcedPlayer
                        : game.Players.OrderByDescending(p => p.Score).ThenBy(p => p.Deaths).FirstOrDefault();
                    game.WinnerPlayer = best?.Session.PlayerGuid ?? 0;
                    game.WinnerTeam = 0;
                    winner = best != null ? $"{best.Session.CharacterName} wins with {best.Score} point(s)" : "Nobody won";
                    game.BannerText = best != null ? $"{best.Session.CharacterName} Wins!" : "Game Over";
                }
                foreach (Participant p in game.Players)
                    p.RespawnAt = null;
            }
            // Nobody stays dead through the scoreboard.
            foreach (Participant p in game.Players.ToList())
                if (Health.IsDead(p.Session))
                    Health.Revive(p.Session);
            game.StateEnds = now + VictoryTime;
            game.BannerAt = now + BannerDelay;
            game.BannerAgainAt = now + BannerDelay * 2;
            // The final scoreboard (with the result) goes before the Victory state that opens the winner banner.
            SendScoreboard(game, final: true);
            SetState(game, StateVictory);
            // The table's "On Game Ended" Links (P6517), while the site's story still runs.
            RaiseGameEnded(game);
            // An Adventure table round ran the site's story (StartRound): Play Mode goes back to what it was.
            if (PlaysStory(game) && !game.WasPlaying && Claims.Get(game.ClaimId) is ClaimModel site)
                Claims.ApplyMode(site, play: false);
            Broadcast(game, $"{Title(game)} is over ({why}). {winner}!");
            log.Info($"{Title(game)} on site {game.ClaimId} ended ({why}): {winner}.");
        }

        /// <summary>
        /// The winner banner's text. The client builds it from InstancedGames.VictoryMessage / GameOverMessage /
        /// DrawMessage and InstancedGame.Teams.DefaultName_t (scoreboard handler FUN_143434580 →
        /// GameData.InstancedGameScoreboard.ScoreboardBanner), none of which this client's StringHashToValue.txt has, so
        /// the banner read "Team 1" whatever happened. The UI script (ScriptsBase.bin) copies that data source into the
        /// banner movie with Invoke('setText', text); the server does the same with the real result once the banner is
        /// open (<see cref="BannerDelay"/> after the Victory state), and once more a moment later in case the window
        /// opened late.
        /// </summary>
        private static void ShowBanner(Game game, DateTime now)
        {
            string text;
            List<Player> viewers;
            lock (sync)
            {
                text = game.BannerText;
                if (now >= game.BannerAgainAt)
                    game.BannerText = null;
                else
                    game.BannerAt = DateTime.MaxValue;
                viewers = game.Players.Select(p => p.Session).Concat(game.Observers).Distinct().ToList();
            }
            if (text == null)
                return;
            string code = $"local w = SoeGui.GetWindow('ScoreboardWinnerBannerWindow') if w then "
                + $"w:GetChild('GFxMovie'):Invoke('setText', {ClientLua.Quote(text)}) end";
            foreach (Player session in viewers)
                if (!session.Disconnected)
                    ClientLua.RunCode(session, code);
        }

        private static void ResetScores(Game game)
        {
            lock (sync)
            {
                foreach (Participant p in game.Players)
                    (p.Kills, p.Deaths, p.Score, p.RespawnAt) = (0, 0, 0, null);
                Array.Clear(game.TeamScores);
                game.WinnerTeam = -1;
                game.WinnerPlayer = 0;
            }
        }

        private static void SetState(Game game, uint state)
        {
            if (game.State == state)
                return;
            game.State = state;
            foreach (Participant player in game.Players.ToList())
                if (!player.Arriving)
                {
                    SendState(player.Session, game);
                    SendHud(player.Session, game);
                }
            foreach (Player watcher in Watchers(game))
            {
                SendState(watcher, game);
                SendHud(watcher, game);
            }
            lock (sync)
                game.ShownBars = BarKey(game);
            Claims.SendGameInfo(game.ClaimId);
        }

        /// <summary>Dev "game": the game here and its players.</summary>
        public static string Describe(Player session)
        {
            EnsureLoaded();
            Game game = GameOf(session) ?? GameAt(session);
            if (game == null)
            {
                lock (sync)
                    return $"No game here. Site games: {string.Join(", ", gamesByClaim.Values.Select(g => $"{Title(g)} on site {g.ClaimId} (state {g.State}, {g.Players.Count} players)"))}";
            }
            Rules now = RulesFor(game);
            lock (sync)
                return $"{Title(game)} (rule set {game.Rules.Id}) on site {game.ClaimId}, table 0x{game.Guid:X}, state {game.State}, "
                    + $"{game.Players.Count}/{game.Rules.MaxPlayers} players (min {game.Rules.MinPlayers}), "
                    + $"{game.Rules.TeamCount} team(s) [{string.Join("/", Enumerable.Range(0, game.Rules.TeamCount).Select(t => $"{TeamName(game, t)} {game.TeamScores.ElementAtOrDefault(t)}"))}], "
                    + $"PvP {game.Rules.PvP}, switch {game.Rules.AllowSwitch}, rules {string.Join(",", game.Rules.RuleRows.Select(r => r.Type))}"
                    + (now.RuleRows.Count != game.Rules.RuleRows.Count || now.TeamCount != game.Rules.TeamCount ? $" (next round: {now.TeamCount} team(s), rules {string.Join(",", now.RuleRows.Select(r => r.Type))})" : "")
                    + ": " + string.Join(", ", game.Players.Select(p => $"{p.Session.CharacterName} t{p.Team} {p.Score}/{p.Kills}/{p.Deaths}"))
                    + DescribeQueue(game);
        }
    }
}
