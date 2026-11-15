// InstancedGames.Players.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// Players and teams: the InstancedGameBase request handler, joining, leaving, being removed or forgotten, observing,
// the trip to the Chaos Caverns after an adventure, picking a team and team names.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>The player's team in their site game as players see it (1-4), or 0 when not in a team game.</summary>
        public static int TeamNumberOf(Player session)
        {
            Game game = GameOf(session);
            if (game == null || game.Rules.TeamCount == 0)
                return 0;
            lock (sync)
                return game.Find(session) is Participant p ? p.Team + 1 : 0;
        }

        /// <summary>
        /// A sub of the family without a request the server handles (the replies a client might send, unknown subs):
        /// logged, not answered.
        /// </summary>
        public static void Unhandled(Player player, string subAndBody)
        {
            EnsureLoaded();
            log.Info($"{player.CharacterName}: instanced game sub {subAndBody}");
        }

        /// <summary>
        /// ObserverRegistration (sub 0x16): watch a game (flag 1; game 0 or unknown = the site's game) or stop watching.
        /// A body shorter than the registration is logged as an unknown sub, as before.
        /// </summary>
        public static void ObserverRegistration(Player player, InstancedGameObserverRegistrationRequest request)
        {
            if (request.Truncated)
            {
                Unhandled(player, $"{InstancedGameSub.ObserverRegistration}: {BitConverter.ToString(request.Tail)}");
                return;
            }
            EnsureLoaded();
            Observe(player, request.Flag == 1 ? GameByGuid(request.Game) ?? GameAt(player) : null, request.Echo);
        }

        /// <summary>InstancedGameRequest (sub 8): join, leave, the queue entry's buttons, respawn, authorship, team.</summary>
        public static void Request(Player player, short type, short value, ulong guid)
        {
            EnsureLoaded();
            log.Info($"{player.CharacterName}: instanced game request {type} for 0x{guid:X}.");
            // A Game Finder offer of a game on another world (its queue entry's Join Now / Leave Queue; L31).
            if (HandleRemoteOffer(player, type, value, guid))
                return;
            switch (type)
            {
                case RequestJoin:
                    JoinGame(player, GameByGuid(guid) ?? GameAt(player));
                    break;
                case RequestLeave:
                    if (!Dequeue(player))
                        Leave(player);
                    break;
                case RequestMembership:
                    // The queue entry's buttons (GaqInstancedGameQueue → FUN_14332d370 / FUN_14332f5c0 →
                    // FUN_1434307f0 / FUN_143432a90): value 1 "Join Now" takes the offered place, 0 "Leave Queue".
                    if (value == 1)
                        JoinGame(player, (guid != 0 ? GameByGuid(guid) : null) ?? GameAt(player));
                    else
                        Dequeue(player);
                    break;
                case RequestRespawn:
                    RequestedRespawn(player);
                    break;
                case RequestGainAuthorship:
                    GainAuthorship(player, (guid != 0 ? GameByGuid(guid) : null) ?? GameAt(player));
                    break;
                case RequestLoseAuthorship:
                    LoseAuthorship(player);
                    break;
                case RequestJoinTeam:
                    SwitchTeam(player, (guid != 0 ? GameByGuid(guid) : null) ?? GameOf(player), value);
                    break;
            }
        }

        /// <summary>Joins the game of the site the player stands on (dev "gamejoin").</summary>
        public static void Join(Player session) => JoinGame(session, GameAt(session));

        /// <summary>Joins a site game (walk-on Join button).</summary>
        private static void JoinGame(Player session, Game game)
        {
            if (game == null)
            {
                Chat.System(session, "There is no game on this build site.");
                return;
            }
            Game current = GameOf(session);
            if (current == game)
                return;
            if (current != null)
                Leave(session);
            if (!game.CanJoin || (game.Queue.Count > 0 && !QueueTurn(game, session)))
            {
                if (game.Disabled)
                {
                    Chat.System(session, "That game is switched off by its owner.");
                    return;
                }
                // Full, or showing its scoreboard (or others are waiting first): wait in its queue.
                Enqueue(game, session);
                return;
            }
            Participant player;
            lock (sync)
            {
                player = new Participant { Session = session, Team = PickTeam(game), Slot = game.NextSlot++ };
                game.Players.Add(player);
            }
            SendMembership(session, game.Guid, true);
            // The 0.695 client keeps the game's settings (team names, PvPAllowed, AllowSwitch, joinable teams, victory
            // messages) from GetConfigurationResponse; it asks on entering the site, a player who joined from elsewhere
            // (Game Finder) may not have them yet.
            SendConfiguration(session, game);
            if (game.State == StateRunning)
                Respawn(game, player);
            else
                MoveToSpawn(game, player, start: true);
            if (!player.Arriving)
                SendState(session, game);
            SendTeamMembers(game);
            // Scoreboard before HUD: the client takes its own team (manager +0xa0, which the HUD's IsSelf bar needs)
            // from the scoreboard's player list (FUN_1434e4a40). The scoreboard re-sends the HUD to everyone when the
            // bars change; the newcomer gets it here otherwise.
            bool barsSent = SendScoreboard(game);
            if (!player.Arriving && !barsSent)
                SendHud(session, game);
            Claims.SendGameInfo(game.ClaimId);
            Broadcast(game, $"{session.CharacterName} joined {Title(game)}" + (game.Rules.TeamCount > 0 ? $" ({TeamName(game, player.Team)})." : "."));
            log.Info($"{session.CharacterName} joined {Title(game)} on site {game.ClaimId} ({game.Players.Count} player(s)).");
        }

        /// <summary>Leaves the player's game (walk-on Leave button, dev "gameleave", walking off the landscape, logout).</summary>
        public static void Leave(Player session)
        {
            Game game = GameOf(session);
            Participant player = game?.Find(session);
            if (player != null)
                RemovePlayer(game, player, "left");
        }

        /// <summary>
        /// A completed adventure's players leave the game and, a moment later (game packets must not share a burst with
        /// the re-zone), travel to a random Chaos Cavern (the underground caverns, <see cref="Caves.TravelRandom"/>).
        /// </summary>
        private static void SendToCaverns(Game game, DateTime now)
        {
            game.ToCavern = false;
            foreach (Participant player in game.Players.ToList())
            {
                RemovePlayer(game, player, "off to a Chaos Cavern");
                lock (sync)
                    cavernTrips.Add((player.Session, now.AddSeconds(2)));
            }
        }

        private static void RemovePlayer(Game game, Participant player, string why)
        {
            lock (sync)
                game.Players.Remove(player);
            Player session = player.Session;
            if (Health.IsDead(session))
                Health.Revive(session);
            SendMembership(session, game.Guid, false);
            // State 0: the client puts the game HUD away (FUN_14343ff60 → FUN_14343bad0).
            SendState(session, game, StateNone);
            // The server's removal (L176): also takes the client out of the observer camera.
            SendRemoval(session, game.Guid);
            SendTeamMembers(game);
            SendScoreboard(game);
            Claims.SendGameInfo(game.ClaimId);
            Broadcast(game, $"{session.CharacterName} left {Title(game)}.");
            log.Info($"{session.CharacterName} left {Title(game)} on site {game.ClaimId} ({why}).");
        }

        /// <summary>The player left the world: out of any game.</summary>
        public static void Forget(Player session)
        {
            Leave(session);
            Dequeue(session, tell: false);
            LoseAuthorship(session, tell: false);
            lock (sync)
                foreach (Game g in gamesByClaim.Values)
                    g.Observers.Remove(session);
        }

        /// <summary>
        /// ObserverRegistration 0x16 (0.589 0x15) {u32, u64 game, u32 flag} (Lua InstancedGame.EnterObserverMode / ExitObserverMode;
        /// the client also sends flag 0 on leaving a game). The server's echo (handler FUN_1434391f0) with flag 1 makes the
        /// client an observer of that game (manager +0x40) and opens GameEvents:OnOpenGameInProgressDialog; flag 0 closes
        /// it. Observers get the game's state, HUD and scoreboard (not the players' re-zones or hits).
        /// </summary>
        private static void Observe(Player session, Game game, uint a)
        {
            Game was;
            lock (sync)
            {
                was = gamesByClaim.Values.FirstOrDefault(g => g.Observers.Contains(session));
                was?.Observers.Remove(session);
                if (game != null && game.Find(session) == null && game.Rules.AllowsObservers)
                    game.Observers.Add(session);
                else
                    game = null;
            }
            if (game == null && was == null)
                return;
            session.Send(new InstancedGameObserverRegistration { Echo = a, Game = game?.Guid ?? was.Guid, Flag = game != null ? 1u : 0u });
            if (game != null)
            {
                SendState(session, game);
                SendScoreboardTo(session, game);
                SendHud(session, game);
                log.Info($"{session.CharacterName} watches {Title(game)} on site {game.ClaimId}.");
            }
            else
            {
                SendState(session, was, StateNone);
                log.Info($"{session.CharacterName} stopped watching {Title(was)}.");
            }
        }

        /// <summary>
        /// The team a newcomer goes to: the emptiest team that allows players (InstancedGame_AllowPlayersTeam&lt;n&gt;;
        /// all of them if none does), then the lowest score.
        /// </summary>
        private static int PickTeam(Game game, Participant except = null)
        {
            if (game.Rules.TeamCount <= 0)
                return 0;
            var open = Enumerable.Range(0, game.Rules.TeamCount).Where(t => TeamAllowsPlayers(game.Rules, t)).ToList();
            if (open.Count == 0)
                open = Enumerable.Range(0, game.Rules.TeamCount).ToList();
            return open.OrderBy(t => game.Players.Count(p => p != except && p.Team == t)).ThenBy(t => game.TeamScores.ElementAtOrDefault(t)).First();
        }

        private static bool TeamAllowsPlayers(Rules set, int team)
            => team >= 0 && team < set.TeamCount && (team >= set.TeamOpen.Length || set.TeamOpen[team]);

        /// <summary>
        /// A team's name as the 0.695 client names it (FUN_1434e7570, used for the scoreboard's team rows and the kill
        /// feed's sourceTeam / targetTeam): game setting InstancedGames_TeamName&lt;id&gt; if the game has one, else
        /// InstancedGame.Teams.DefaultName_&lt;id&gt; (CodeStringMappings: _1 = text 564623 "Team Cobalt", _2 = 564624 "Team
        /// Gold"; _0 = 564622 "FFA Team"), else "Team %d" — with id the client's number, team + 1 (<see cref="ClientSide"/>).
        /// The bars, chat lines and banner use the same names so they read like the client's own rows.
        /// </summary>
        private static string TeamName(int team) => (team + 1) switch { 1 => "Team Cobalt", 2 => "Team Gold", int id => $"Team {id}" };

        /// <summary>A team's name in this game: its InstancedGames_TeamName&lt;n&gt; setting when set (as the 0.695 client
        /// names it, FUN_1434e7570), else the default names above.</summary>
        private static string TeamName(Game game, int team)
        {
            string own = game?.Rules.TeamNames.ElementAtOrDefault(team);
            return !string.IsNullOrWhiteSpace(own) ? own : TeamName(team);
        }

        private static string Title(Game game) => NameOf(game) is { Length: > 0 } name ? name : game.Rules.Name;

        /// <summary>
        /// The server ends a player's observation: ObserverRegistration {u32 0, u64 game, u32 flag 0} (FUN_1434ea130: clears
        /// +0x40, leaves chat channel 0x11, closes the game-in-progress dialog), state 0, then the removal (observer camera off).
        /// </summary>
        private static void EndObservation(Player session, Game game)
        {
            session.Send(new InstancedGameObserverRegistration { Echo = 0, Game = game.Guid, Flag = 0 });
            SendState(session, game, StateNone);
            SendRemoval(session, game.Guid);
            log.Info($"{session.CharacterName} no longer watches {Title(game)} (the game ended).");
        }
    }
}
