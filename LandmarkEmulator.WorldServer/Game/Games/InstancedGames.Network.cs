// InstancedGames.Network.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// InstancedGameBase packets shared by the parts: the site record in the claim packets, a line to every player,
// membership, state and removal packets, and who watches a game.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>
        /// The site's game as the claim record and ClaimInfoUpdate carry it (<see cref="ClaimsGameInfo"/>; reader
        /// FUN_142cffe50 → claim entry +0x140, read by the walk-on window FUN_142d2b3f0): u64 game (0 = none), u32
        /// state, bool can join, u32 queue size, u32 min players, u32 current players, u32 difficulty (shown as
        /// "Difficulty Tier n" when not 0), u32 max players, bool, name {u32 text id, string (used when not empty)},
        /// restriction tags {u32 count; u32, string} (always none); all zero, and an empty name, for a site without a
        /// game. The last u32 (0.695 FUN_142d9fc20, entry +0x15c) is the game's team count: the walk-on fill (part_0069
        /// ~20740) reads the entry as +0x148 state, +0x154 max, +0x158 min, +0x15c, +0x160 current, +0x164 difficulty,
        /// and the walk-on window FUN_142dc9660 offers "Switch Team" (CanSwitchTeam) only when +0x15c is ≥ 2, the
        /// player is in the game and not queued (and, from state 6 on, with InstancedGames_AllowSwitch) — exactly
        /// IgRuleSets DEFAULT_TEAM_COUNT's values: 2 for the team sets 3 / 4 / 6, 0 for the free-for-all 2 / 5 / 7, 1
        /// for the Adventure 8 (agent-leads-sweep.md L37) [I strong]. The game's own count (its settings may change
        /// it), not just the rule set's default, never below 0.
        /// </summary>
        public static ClaimsGameInfo GameInfo(ulong claimId)
        {
            Game game = GameOn(claimId);
            lock (sync)
            {
                return new ClaimsGameInfo
                {
                    Game = game?.Guid ?? 0ul,
                    State = game?.State ?? StateNone,
                    CanJoin = game?.CanJoin ?? false,
                    Queued = (uint)(game?.Queue.Count ?? 0),
                    MinPlayers = (uint)(game?.Rules.MinPlayers ?? 0),
                    Players = (uint)(game?.Players.Count ?? 0),
                    Difficulty = (uint)(game?.Rules.Difficulty ?? 0),
                    MaxPlayers = (uint)(game?.Rules.MaxPlayers ?? 0),
                    Unknown0 = false,
                    NameId = game?.Rules.NameId ?? 0u,
                    Name = game != null ? NameOf(game) : "",
                    Unknown1 = 0u,
                    TeamCount = (uint)Math.Max(0, game?.Rules.TeamCount ?? 0),
                };
            }
        }

        private static void Broadcast(Game game, string text)
        {
            foreach (Participant player in game.Players.ToList())
                Chat.System(player.Session, text);
        }

        /// <summary>
        /// InstancedGamePlayerRemovalPacket 0x10D sub 0x14 (0.589 0x13; 0.695 dispatcher case 0x12, reader FUN_1434dbfb0,
        /// consumed exactly) [P]: u64 game (the handler doesn't read it). Handler FUN_1434e8cd0: the full reset
        /// FUN_1434e2330 (state 0 — closing the end-of-game scoreboard when it was 7 —, game +0x38 and observed game +0x40
        /// cleared, team members / scoreboard lists emptied; the same reset Membership value 0 runs, FUN_1434e93e0 type 6),
        /// then, if the camera is in mode 0x20 (the observer camera of Lua InstancedGame.EnterObserverMode,
        /// FUN_143604470), back to the previous camera (FUN_142d4eaa0(client, 0)). Its last block (leave chat channel
        /// 0x11, GameEvents:OnCloseGameInProgressDialog when +0x40 was set) never runs, as the reset has already cleared
        /// +0x40; ObserverRegistration flag 0 (FUN_1434ea130) is what does that. Sent after Membership 0 + State 0 when
        /// the server takes a player out of a game, and after ObserverRegistration 0 when it ends an observation.
        /// </summary>
        private static void SendRemoval(Player session, ulong game)
            => session.Send(new InstancedGamePlayerRemoval { Game = game });

        /// <summary>
        /// Request sub 8 type 6 (HandleGameRequestPacket FUN_143438d00): i16 type, i16 result, i16 value, i16, i16,
        /// u64 game, u32, string. Value 1 = the player is in the game (Leave button), 0 = out of it.
        /// </summary>
        private static void SendMembership(Player session, ulong game, bool inGame)
        {
            session.Send(new InstancedGameRequestReply
            {
                Type = RequestMembership, Result = 1, Value = (ushort)(inGame ? 1 : 0), Value2 = 0, Value3 = 0, Game = game, NameId = 0, Name = ""
            });
        }

        /// <summary>
        /// State sub 6 (reader FUN_143427fe0, handler FUN_143438fe0): u32 state (manager +0x28), u32 next state (+0x2c),
        /// u32 duration ms (+0x48), u64 game. State 4 with next 6 starts the client's countdown clock (+0x98, +0x90).
        /// </summary>
        private static void SendState(Player session, Game game, uint? state = null)
        {
            uint s = state ?? game.State;
            uint next = s == StateWaitingForReady ? StateRunning : 0;
            int ms = s == StateWaitingForReady ? (int)Math.Max(0, (game.StateEnds - GameClock.UtcNow).TotalMilliseconds) : 0;
            session.Send(new InstancedGameState { State = s, NextState = next, DurationMs = (uint)ms, Game = game.Guid });
        }

        /// <summary>
        /// Scoreboard sub 3 (reader 0.589 FUN_143427ea0, 0.695 the same body; handler 0.589 FUN_143434580, 0.695
        /// FUN_1434e4a40 → GameData.InstancedGameScoreboard, the PvPScoreboard window Tab opens and the end-of-game
        /// banner): teams (+0x18) {u32 id, name {u32 text id, string}, f64 values (team columns), bool}, players (+0x30)
        /// {u32 team, u64 guid, name, f64 values (player columns, "Param1".. in the window, sorted by the first), bool},
        /// a u64 list, three string lists (unused, team column names, player column names: the header), i32 result
        /// (+0xc0), bool rebuild (+0xc4). See <see cref="BuildScoreboard"/>.
        /// </summary>
        private static List<Player> Watchers(Game game)
        {
            lock (sync)
                return game.Observers.Where(o => o.RezoneTarget == null).ToList();
        }
    }
}
