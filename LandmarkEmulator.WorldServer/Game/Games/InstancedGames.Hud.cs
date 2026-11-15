// InstancedGames.Hud.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// The game HUD: entries and score bars (sent again only when they change), the overhead prop states and interactions
// (control-point labels and capture bars).

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>A HUD entry (<see cref="InstancedGameHudEntry"/>, which has the layout) with a label and no text id.</summary>
        private static InstancedGameHudEntry HudEntry(string label, uint endTime = 0, int value = 0, int colour = 0, bool team = false,
            ulong player = 0) => new()
        {
            TextId = 0,                                  // +0x00 text id (none: the label string is used)
            Label = label,                               // +0x08
            Value = value,                               // +0x34
            Colour = colour,                             // +0x30
            EndTime = endTime,                           // +0x3c
            Unknown38 = 0,                               // +0x38
            Team = team,
            Player = player
        };

        /// <summary>
        /// The client's number for a side. Team games number their teams from 1: index 0 of the scoreboard's team list
        /// is the "FFA Team" slot (InstancedGame.Teams.DefaultName_0; _1 / _2 are "Team Cobalt" / "Team Gold"), which the
        /// scoreboard handler FUN_1434e4a40 never shows as a team row, and the result +0xc0 names the winning row. So
        /// server team t is t + 1 wherever the client compares it with its own team or colours by it (palette in
        /// FUN_1434e2f70 / FUN_1434e4a40: index % 11 of AF7FAF, 0034f8, ff0000, D4AB1F, 00cc00, FF7F7F, 7F7FFF, 7FFF7F,
        /// FFFF7F, FF7FFF, 7FFFFF; -1 FFFFFF). Free-for-all sides (player slots) and -1 (nobody) are sent as they are.
        /// </summary>
        private static int ClientSide(Game game, int side) => side < 0 ? -1 : game.Rules.TeamCount > 0 ? side + 1 : side;

        /// <summary>One score-HUD progress bar: label, value, colour (palette index), team entry or the player's guid.</summary>
        private readonly record struct Bar(string Label, int Value, int Colour, bool Team, ulong Player);

        /// <summary>
        /// The score bars show while a round is on and through its end screens: in competitive games, and in cooperative
        /// ones (one team, or free for all without PvP) that have a score to reach.
        /// </summary>
        private static bool BarsShown(Game game) => (!game.Rules.Cooperative || ScoreGoal(game) > 0)
            && (game.State == StateRunning || game.State == StateVictory || game.State == StateFinishing);

        /// <summary>The score the bars fill towards: the rule set's team / player point limit, 0 = none.</summary>
        private static int ScoreGoal(Game game) => game.Rules.TeamCount > 0 ? game.Rules.TeamPointLimit : game.Rules.PointLimit;

        /// <summary>
        /// The bar entries for one viewer, best first: every team in team games; in free for all the leader and the
        /// runner-up, plus the viewer when neither. The 0.695 client picks two of them itself (FUN_1434e2f70): the
        /// viewer's own (IsSelf, arrow) and the best other one, the higher value on top. With no own team known (an
        /// observer, manager +0xa0 = -1) it keeps the two best in a single pass that only works on a best-first list.
        /// </summary>
        private static List<Bar> Bars(Game game, Player viewer)
        {
            lock (sync)
            {
                if (game.Rules.TeamCount > 0)
                    return Enumerable.Range(0, game.TeamScores.Length)
                        .OrderByDescending(t => game.TeamScores[t]).ThenBy(t => t)
                        .Select(t => new Bar(TeamName(game, t), game.TeamScores[t], ClientSide(game, t), true, 0)).ToList();
                List<Participant> shown = game.Players.OrderByDescending(p => p.Score).ThenBy(p => p.Slot).Take(2).ToList();
                Participant me = viewer != null ? game.Find(viewer) : null;
                if (me != null && !shown.Contains(me))
                    shown.Add(me);
                return shown.Select(p => new Bar(p.Session.CharacterName ?? "", p.Score, p.Slot, false, p.Session.PlayerGuid)).ToList();
            }
        }

        /// <summary>
        /// What the bars show (empty when hidden): the state and every score they are built from. The HUD is re-sent
        /// when this changes (<see cref="RefreshBars"/>), i.e. per score change, never per tick.
        /// </summary>
        private static string BarKey(Game game)
        {
            if (!BarsShown(game))
                return "";
            lock (sync)
                return game.Rules.TeamCount > 0
                    ? $"{game.State}|{ScoreGoal(game)}|{string.Join(",", game.TeamScores)}"
                    : $"{game.State}|{ScoreGoal(game)}|{string.Join(",", game.Players.Select(p => $"{p.Session.PlayerGuid:X}:{p.Score}"))}";
        }

        /// <summary>The HUD to every player in place and every observer; notes what the bars now show.</summary>
        private static void SendHudAll(Game game)
        {
            List<Participant> players;
            lock (sync)
            {
                players = game.Players.Where(p => !p.Arriving).ToList();
                game.ShownBars = BarKey(game);
            }
            foreach (Participant p in players)
                SendHud(p.Session, game);
            foreach (Player watcher in Watchers(game))
                SendHud(watcher, game);
        }

        /// <summary>Re-sends the HUD to everyone when the score bars changed; true if it did.</summary>
        private static bool RefreshBars(Game game)
        {
            string key = BarKey(game);
            lock (sync)
                if (key == game.ShownBars)
                    return false;
            SendHudAll(game);
            return true;
        }

        /// <summary>
        /// PropState (InstancedGameBase sub 0x12, 0.695 number; 0.589 0x11; handler FUN_1434e8ea0; trace/0695/agent-leads2-a.md L32) [P]:
        /// {bool clear all, u32 n × {u32 0, u32 0, string label, u64 prop, i32 controller (-1 nobody → "Not Controlled",
        /// 0 a player → that player's name, n ≥ 1 team n → the team's name), u64 the controlling player}}. It puts the
        /// client's overhead "InstancedGameObject" indicator (HudIndicators row 22) over each control point, labelled with
        /// its holder. Sent with the HUD, only when the holders changed for that client; cleared when the round is over.
        /// </summary>
        private static void SendPropStates(Player session, Game game)
        {
            if (!ControlLabels)
                return;
            bool show = game.State == StateRunning && game.Rules.ZoneControl;
            List<(ulong Guid, string Name, int Controller, ulong Player)> points;
            lock (sync)
                points = show ? game.Points.Select(cp =>
                {
                    Participant holder = cp.Owner < 0 || game.Rules.TeamCount > 0 ? null : game.Players.FirstOrDefault(p => p.Slot == cp.Owner);
                    int controller = cp.Owner < 0 ? -1 : game.Rules.TeamCount > 0 ? ClientSide(game, cp.Owner) : 0;
                    return (cp.Guid, cp.Name, controller, holder?.Session.PlayerGuid ?? 0ul);
                }).ToList() : new();
            string key = string.Join(";", points.Select(x => $"{x.Guid:X}.{x.Controller}.{x.Player:X}"));
            var id = (session, game.Guid);
            if (shownPropStates.TryGetValue(id, out string shown) ? shown == key : key.Length == 0)
                return;
            if (key.Length == 0)
                shownPropStates.TryRemove(id, out _);
            else
                shownPropStates[id] = key;
            session.Send(new InstancedGamePropState
            {
                ClearAll = true,                         // replace what the client holds
                Entries = points.Select(p => new InstancedGamePropStateEntry
                {
                    Unknown0 = 0, Unknown4 = 0, Label = p.Name, Prop = p.Guid, Controller = p.Controller, Player = p.Player
                }).ToList()
            });
        }

        /// <summary>
        /// PropInteraction (InstancedGameBase sub 0x13, 0.695 number; 0.589 0x12; reader FUN_1434d7570, handler
        /// FUN_1434e8d70; trace/0695/agent-leads2-a.md L32) [P]: {u64 player, u64 prop, u32 start, i32 duration ms}. A
        /// positive duration puts a capture bar over the prop (FUN_1434f2c10: (client clock FUN_142cd2690 − start) /
        /// duration, coloured by the player's team); 0 removes it. The start is on the client's own clock, which the
        /// client reports in its KeepAlives (<see cref="Player.ClientClockNow"/>), so it is written per client. The
        /// bar only rises, so a point left alone (our progress decays) or contested gets a 0, and a fresh bar, back-dated by
        /// the progress kept, when a side takes it up again [I: when live sent it].
        /// </summary>
        private static void SendPropInteractions(Player session, Game game)
        {
            if (!ControlLabels || session.ClientClockNow is not uint clientNow)
                return;
            bool show = game.State == StateRunning && game.Rules.ZoneControl;
            var bars = new List<(ulong Prop, ulong Player, DateTime? Origin)>();
            int duration = (int)(game.Rules.CaptureSeconds * 1000f);
            lock (sync)
                foreach (ControlPoint cp in game.Points)
                    bars.Add((cp.Guid, cp.CapturePlayer, show ? cp.CaptureOrigin : null));
            DateTime now = GameClock.UtcNow;
            foreach (var (prop, player, origin) in bars)
            {
                string key = origin is DateTime o ? $"{player:X}.{o.Ticks}.{duration}" : "";
                var id = (session, prop);
                if (shownInteractions.TryGetValue(id, out string shown) ? shown == key : key.Length == 0)
                    continue;
                if (key.Length == 0)
                    shownInteractions.TryRemove(id, out _);
                else
                    shownInteractions[id] = key;
                session.Send(new InstancedGamePropInteraction
                {
                    Player = player,
                    Prop = prop,
                    Start = origin is DateTime start ? unchecked(clientNow - (uint)Math.Max(0, (now - start).TotalMilliseconds)) : 0u,
                    DurationMs = origin != null ? duration : 0
                });
            }
        }

        private static void SendHud(Player session, Game game)
        {
            SendPropStates(session, game);
            SendPropInteractions(session, game);
            var hud = new InstancedGameHud { Title = HudEntry(Title(game)) };
            uint now = (uint)ServerClock.Milliseconds;
            if (game.State == StateRunning && game.Rules.HasTimeLimit)
                hud.Timers.Add(HudEntry("Time Left", now + (uint)Math.Max(0, (game.RoundEnds - GameClock.UtcNow).TotalMilliseconds)));
            else if (game.State == StateWaitingForReady)
                hud.Timers.Add(HudEntry("Starts In", now + (uint)Math.Max(0, (game.StateEnds - GameClock.UtcNow).TotalMilliseconds)));
            hud.WaveProgressCount = 0;                   // wave progress
            // Control indicators (InstancedGameScoreHUD.ControlIndicators): entry +0x34 progress (%), +0x30 the taking
            // side's colour, +0x3c owned, +0x38 the holder's colour (team sides as the client numbers them, ClientSide).
            List<ControlPoint> points;
            lock (sync)
                points = game.State == StateRunning ? game.Points.ToList() : new List<ControlPoint>();
            foreach (ControlPoint cp in points)
            {
                // ControlIndicator.as: bar height = Progress / 100 in ProgressColor; owned points show the holder's colour.
                bool taking = cp.Capturer >= 0;
                hud.ControlIndicators.Add(new InstancedGameHudEntry
                {
                    TextId = 0,
                    Label = cp.Name,
                    Value = (int)(taking ? (uint)Math.Round(cp.Progress * 100f) : cp.Owner >= 0 ? 100u : 0u),
                    Colour = ClientSide(game, taking ? cp.Capturer : cp.Owner),
                    EndTime = cp.Owner >= 0 ? 1u : 0u,
                    Unknown38 = ClientSide(game, cp.Owner)
                });
            }
            hud.ScoreBars = ScoreBars(session, game);
            // The two entry lists (body +0xa0 / 0.695 +0xb0, +0xb8 / +0xc8) stay empty: the handler does not read them.
            hud.State = game.State;
            hud.FinishingMs = game.State == StateFinishing ? (uint)Math.Max(0, (game.StateEnds - GameClock.UtcNow).TotalMilliseconds - 1000) : 0u;
            session.Send(hud);
        }

        /// <summary>
        /// The HUD's progress-bar groups (trace/0695/hud-progress-695.md): u32 n, then per group (0x40 bytes; 0.589
        /// FUN_143429ea0 → FUN_143428640, 0.695 FUN_1434d9bb0 → FUN_1434d8360) u32 text id (+0x00), string label
        /// (+0x08), bool time (+0x20: the header's Type "Time", else "Int"), i32 total (+0x24), entry list (+0x28).
        /// Group g (at most 5) fills InstancedGameScoreHUD.ProgressBars.ProgressBar&lt;g&gt;: row 0 "LabelTotal" {Label,
        /// Type, Value = total}, rows 1-2 "ProgressBar" {Color, Value, Position = entry +0x30, IsSelf, Label (0.695)}.
        /// ProgressBarsDisplay.as draws the header label with the total as its amount and each bar's value out of that
        /// total (values above it are capped). (0.589 made a row of every entry in order and printed Position instead of a
        /// label, so it was sent the leader and its own bar only.) One group: the scores, out of the point limit (or out
        /// of the best score when the rules have none).
        /// </summary>
        private static List<InstancedGameHudBars> ScoreBars(Player session, Game game)
        {
            List<Bar> bars = BarsShown(game) ? Bars(game, session) : null;
            if (bars == null || bars.Count == 0)
                return new();
            int goal = ScoreGoal(game);
            return new()
            {
                new InstancedGameHudBars
                {
                    TextId = 0,                                          // +0x00 text id
                    Label = goal > 0 ? "Score Limit" : "Top Score",      // +0x08 header label
                    IsFloat = false,                                     // +0x20 Type "Int"
                    Total = goal > 0 ? goal : Math.Max(1, bars.Max(b => b.Value)), // +0x24 total = every bar's maximum
                    Bars = bars.Select(b => HudEntry(b.Label, 0, b.Value, b.Colour, b.Team, b.Player)).ToList()
                }
            };
        }
    }
}
