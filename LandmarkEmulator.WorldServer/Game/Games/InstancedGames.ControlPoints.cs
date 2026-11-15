// InstancedGames.ControlPoints.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// Zone control: the control point props of a round, capturing and holding them, ticks of points, capture announcements,
// and the dev listing of their state.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        private const uint ControlPointProp = 1224;

        /// <summary>
        /// A control point's holder for an IF Gate (row 110 "Owning Team", 577709): the team number as the client counts
        /// them (1-based, 0 = nobody / free-for-all slot), from whichever running game has that point.
        /// </summary>
        public static int ControlPointOwner(ulong propGuid)
        {
            lock (sync)
                foreach (Game game in gamesByClaim.Values)
                    foreach (ControlPoint cp in game.Points)
                        if (cp.Guid == propGuid)
                            return cp.Owner < 0 ? 0 : game.Rules.TeamCount > 0 ? cp.Owner + 1 : 0;
            return 0;
        }

        /// <summary>The site's control points (props 1224), all neutral, for a new round.</summary>
        private static void SetUpControlPoints(Game game, DateTime now)
        {
            var found = Props.PlacedOf(game.Zone, new HashSet<uint> { ControlPointProp })
                .Where(p => Claims.ClaimAt(game.Zone, p.Position) == game.ClaimId).OrderBy(p => p.Guid).ToList();
            lock (sync)
            {
                game.Points.Clear();
                for (int i = 0; i < found.Count; i++)
                    game.Points.Add(new ControlPoint
                    {
                        Guid = found[i].Guid,
                        Position = found[i].Position,
                        Radius = 5f * (Props.Find(found[i].Guid)?.Spawn.Scale.X ?? 1f),
                        Name = found[i].Name.Length > 0 ? found[i].Name : $"Point {(char)('A' + i % 26)}"
                    });
                game.NextScoreTick = now.AddSeconds(game.Rules.TickSeconds);
                game.LastControlTick = now;
            }
        }

        /// <summary>A player's side for control points: their team, or their own slot in a free-for-all.</summary>
        private static int SideOf(Game game, Participant p) => game.Rules.TeamCount > 0 ? p.Team : p.Slot;

        /// <summary>
        /// Control points: a side standing alone on a point (within its radius, alive) takes it over the rule's Time to
        /// Capture; taking it scores Points Per Capture; every Score Tick Interval each point scores Points Per Score
        /// Tick for its holder. The HUD's control indicators follow (progress, holder).
        /// </summary>
        private static void TickControlPoints(Game game, DateTime now)
        {
            float dt = (float)Math.Clamp((now - game.LastControlTick).TotalSeconds, 0, 1);
            game.LastControlTick = now;
            bool hudChanged = false;
            var events = new List<(ControlPoint Point, int Side)>();
            lock (sync)
            {
                foreach (ControlPoint cp in game.Points)
                {
                    var sides = game.Players.Where(p => p.RespawnAt == null && !p.Arriving && !Health.IsDead(p.Session)
                            && Vector3.Distance(p.Session.Position, cp.Position) <= cp.Radius)
                        .Select(p => SideOf(game, p)).Distinct().ToList();
                    if (sides.Count == 1 && sides[0] != cp.Owner)
                    {
                        if (cp.Capturer != sides[0])
                        {
                            cp.Capturer = sides[0];
                            cp.Progress = 0f;
                            cp.CaptureOrigin = null;
                            hudChanged = true;
                        }
                        if (cp.CaptureOrigin == null)
                        {
                            cp.CaptureOrigin = now.AddSeconds(-cp.Progress * game.Rules.CaptureSeconds);
                            cp.CapturePlayer = game.Players.FirstOrDefault(p => SideOf(game, p) == sides[0]
                                && Vector3.Distance(p.Session.Position, cp.Position) <= cp.Radius)?.Session.PlayerGuid ?? 0ul;
                        }
                        // The HUD's control indicator follows in CaptureHudSteps steps (the overhead bar runs on the
                        // client's clock, PropInteraction): re-sending it every tick sent ~700 packets a second (2026-10-17).
                        int step = (int)(cp.Progress * CaptureHudSteps);
                        cp.Progress += dt / game.Rules.CaptureSeconds;
                        hudChanged |= (int)(cp.Progress * CaptureHudSteps) != step;
                        if (cp.Progress >= 1f)
                        {
                            cp.Owner = cp.Capturer;
                            cp.Capturer = -1;
                            cp.Progress = 0f;
                            cp.CaptureOrigin = null;
                            AddSideScore(game, cp.Owner, game.Rules.PointsPerCapture);
                            events.Add((cp, cp.Owner));
                        }
                    }
                    else if (cp.CaptureOrigin != null)
                    {
                        cp.CaptureOrigin = null;     // contested, left or held: the client's bar goes (PropInteraction)
                        hudChanged = true;
                    }
                    if (sides.Count == 0 && cp.Progress > 0f)
                    {
                        int step = (int)MathF.Ceiling(cp.Progress * CaptureHudSteps);
                        cp.Progress = Math.Max(0f, cp.Progress - dt / game.Rules.CaptureSeconds);
                        if (cp.Progress == 0f)
                            cp.Capturer = -1;
                        hudChanged |= (int)MathF.Ceiling(cp.Progress * CaptureHudSteps) != step;
                    }
                }
                if (now >= game.NextScoreTick)
                {
                    game.NextScoreTick = now.AddSeconds(game.Rules.TickSeconds);
                    foreach (ControlPoint cp in game.Points.Where(c => c.Owner >= 0))
                        AddSideScore(game, cp.Owner, game.Rules.PointsPerTick);
                    hudChanged |= game.Points.Any(c => c.Owner >= 0);
                }
            }
            foreach ((ControlPoint cp, int side) in events)
                AnnounceCapture(game, cp, side, game.Players.FirstOrDefault(p => SideOf(game, p) == side));
            if (hudChanged)
            {
                // Control indicators and score bars: players and observers (the bars' key is noted so the
                // scoreboard below does not send the HUD a second time).
                SendHudAll(game);
                if (events.Count > 0 || now.AddSeconds(game.Rules.TickSeconds) == game.NextScoreTick)
                    SendScoreboard(game);
            }
            CheckScoreVictory(game, now);
        }

        /// <summary>
        /// A control point changed hands: the ControlPtTaken event (type 9, kill-feed line 564493), a chat line, and the
        /// point's "When control point is captured..." Links (577708) with the taker as triggering character.
        /// </summary>
        private static void AnnounceCapture(Game game, ControlPoint cp, int side, Participant taker)
        {
            var message = new InstancedGameEvent
            {
                Type = 9,                            // InstancedGame.ControlPtTaken
                Team = game.Rules.TeamCount > 0 ? ClientSide(game, side) : taker != null ? ClientSide(game, taker.Team) : -1,
                OtherTeam = -1,
                Actor = taker?.Session.PlayerGuid ?? 0ul,
                OtherActor = cp.Guid,
                TargetName = "",
                SourceName = taker?.Session.CharacterName ?? ""
            };
            // Players and watchers: an observer's HUD (game state 9) loads the kill / status feed too (phaseE3-ui.md F1).
            List<Player> viewers = game.Players.Where(p => !p.Arriving).Select(p => p.Session).Concat(Watchers(game)).Distinct().ToList();
            viewers.SendToAll(message);
            Broadcast(game, $"{(game.Rules.TeamCount > 0 ? TeamName(game, side) : taker?.Session.CharacterName ?? "Someone")} took {cp.Name}.");
            log.Info($"{Title(game)}: {cp.Name} taken by side {side}.");
            StoryFire(cp.Guid, ControlPointCapturedEvent, taker?.Session);
        }

        /// <summary>Dev "gamepoint": the zone control state.</summary>
        public static string DescribePoints(Player session)
        {
            Game game = GameOf(session) ?? GameAt(session);
            if (game == null)
                return "No game here.";
            lock (sync)
                return string.Join("; ", game.Points.Select(c => $"{c.Name} owner {c.Owner} capturer {c.Capturer} {c.Progress:P0}"))
                    + $" | teams {string.Join("/", game.TeamScores)}";
        }
    }
}
