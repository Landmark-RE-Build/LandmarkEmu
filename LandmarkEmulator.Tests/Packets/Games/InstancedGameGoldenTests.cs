// InstancedGameGoldenTests.cs: the send-site goldens of the InstancedGame family (0x10D, u32 sub, the site games),
// recorded on the code before the family got its new-form models (rewrite Phase 4 lane L6, commit A of the per-family
// recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The InstancedGame family (<see cref="InstancedGames"/>) as whole wire packets: <c>Golden/Packets/InstancedGame/
    /// World-Send-&lt;case&gt;.hex</c>, what a player is sent by each server-to-client builder. A game needs a placed Game
    /// Table on a build site and the client's Ig* tables, which the tests do not ship, so the builders are called directly
    /// (by reflection: they and the game type are private) on a game made by hand with an empty game data folder: the
    /// membership and queue requests (sub 8), state (6), removal (0x14), matchmaking (0x1A), the admin monitor (2), the end
    /// of an observation (0x16, then 6 and 0x14), team members (0x15), the scoreboard (3), kill / capture / point events
    /// (7), the HUD (9), control point states and interactions (0x12 / 0x13), the editor's recipe (4, with and without a
    /// game) and the configuration (0xE). The client's requests are pinned by the sub sweep (Golden/Sweep/0x010D).
    /// </summary>
    public sealed class InstancedGameGoldenTests
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const ulong PlayerGuid = 0x10D0_0001, OtherGuid = 0x10D0_0002, GameGuid = 0x10D0_00A1, PointGuid = 0x10D0_00C1;
        private const ulong Claim = 0x10D0_0C1A;

        public static IEnumerable<object[]> Cases => new[]
        {
            "MembershipIn", "MembershipOut", "State", "StateNone", "Removal", "QueueRequest", "Matchmaking",
            "AdminMonitor", "AdminMonitorEmpty", "EndObservation", "TeamMembers", "Scoreboard", "KillEvent",
            "PointEvent", "Capture", "Hud", "PropStates", "PropInteractions", "RecipeNone", "Recipe", "Configuration",
        }.Select(c => new object[] { c });

        // Sweep-proof (tools/refactor/README.md, player sweep): a session argument or field value is converted to the
        // Player a swept member takes.
        private static object Call(string name, params object[] args) => Private.Call(typeof(InstancedGames), name, args);

        private static Type Nested(string name) => typeof(InstancedGames).GetNestedType(name, BindingFlags.NonPublic | BindingFlags.Public);

        private static object New(string type, params (string Field, object Value)[] fields)
        {
            object o = Activator.CreateInstance(Nested(type), nonPublic: true);
            foreach ((string field, object value) in fields)
            {
                FieldInfo info = o.GetType().GetField(field, Any);
                info.SetValue(o, Private.As(info.FieldType, value));
            }
            return o;
        }

        private static void Add(object owner, string list, object item)
            => ((System.Collections.IList)owner.GetType().GetField(list, Any).GetValue(owner)).Add(item);

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            // The game's names and table settings are read from the world database: an empty stand-in.
            using IDisposable database = PlayerGoldenDatabase.Use();
            // The client's gameData/*.txt tables on an empty folder: the site-game tables load empty (no rule sets, roles or
            // general settings) and go back to unloaded afterwards.
            string folder = Path.Combine(AppContext.BaseDirectory, "InstancedGameGoldenData");
            Directory.CreateDirectory(folder);
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            using var tables = new DefinitionsStaticState(typeof(InstancedGames));
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build();
            try
            {
                WorldSession player = world.Session(PlayerGuid, "Gamer");
                WorldSession other = world.Session(OtherGuid, "Rival");
                var rules = new InstancedGames.Rules { Id = 2, NameId = 0x10D2, Name = "Deathmatch", TeamCount = 2, TeamPointLimit = 10 };
                // The (empty) tables loaded, then the hand-made rule set as the one Game Table prop 1225 stands for.
                Call("EnsureLoaded");
                ((Dictionary<uint, InstancedGames.Rules>)typeof(InstancedGames).GetField("rules", Any).GetValue(null))[rules.Id] = rules;
                ((Dictionary<uint, uint>)typeof(InstancedGames).GetField("placementProps", Any).GetValue(null))[1225u] = rules.Id;
                object game = New("Game", ("Guid", GameGuid), ("PropId", 1225u), ("ClaimId", Claim), ("Zone", player.Player.ZoneId),
                    ("Rules", rules), ("State", InstancedGames.StateRunning), ("TeamScores", new[] { 3, 5 }), ("CustomName", "Arena"));
                object me = New("Participant", ("Session", player), ("Team", 0), ("Slot", 0), ("Kills", 2), ("Deaths", 1), ("Score", 3));
                object them = New("Participant", ("Session", other), ("Team", 1), ("Slot", 1), ("Kills", 1), ("Score", 5));
                Add(game, "Players", me);
                Add(game, "Players", them);
                object point = New("ControlPoint", ("Guid", PointGuid), ("Name", "North"), ("Owner", 1), ("Capturer", 0),
                    ("Progress", 0.5f), ("CapturePlayer", PlayerGuid));
                Add(game, "Points", point);
                FakeWorld.Drain(player);
                FakeWorld.Drain(other);
                switch (name)
                {
                    case "MembershipIn": Call("SendMembership", player, GameGuid, true); break;
                    case "MembershipOut": Call("SendMembership", player, GameGuid, false); break;
                    case "State": Call("SendState", player, game, null); break;
                    case "StateNone": Call("SendState", player, game, (uint?)InstancedGames.StateNone); break;
                    case "Removal": Call("SendRemoval", player, GameGuid); break;
                    case "QueueRequest": Call("SendQueueRequest", player, (short)5, 3, 2, 40, GameGuid, 0x10D2u, "Arena"); break;
                    case "Matchmaking": Call("SendMatchmaking", player, (1u, 2u, 3u, 4u), 1u, 0x5ul); break;
                    case "AdminMonitor":
                        player.Send(InstancedGames.AdminMonitorMessage(new()
                        {
                            new("Site 1", "Deathmatch", 0), new("Gamer", "team 1", 2), new(null, null, 1),
                        }));
                        break;
                    case "AdminMonitorEmpty":
                        player.Send(InstancedGames.AdminMonitorMessage(new()));
                        break;
                    case "EndObservation": Call("EndObservation", player, game); break;
                    case "TeamMembers": Call("SendTeamMembers", game); break;
                    case "Scoreboard": Call("SendScoreboardTo", player, game); break;
                    case "KillEvent": Call("SendEvent", game, 1u, me, them); break;
                    case "PointEvent": Call("SendPointEvent", game, 10u, PlayerGuid, "Gamer", 1, 4); break;
                    case "Capture": Call("AnnounceCapture", game, point, 0, me); break;
                    case "Hud": Call("SendHud", player, game); break;
                    case "PropStates":
                        // Zone control: the control points' labels (only shown while a zone control round is on).
                        rules.ZoneControl = true;
                        Call("SendPropStates", player, game);
                        break;
                    case "PropInteractions":
                        // A point being taken (since a second ago), timed against the client's clock (KeepAlive).
                        rules.ZoneControl = true;
                        point.GetType().GetField("CaptureOrigin", Any).SetValue(point, (DateTime?)GameClock.UtcNow.AddSeconds(-1));
                        player.NoteClientClock(5000);
                        Call("SendPropInteractions", player, game);
                        break;
                    case "RecipeNone": Call("SendRecipe", player, null, false); break;
                    case "Recipe": Call("SendRecipe", player, game, true); break;
                    case "Configuration": Call("SendConfiguration", player, game); break;
                    default: throw new ArgumentException(name);
                }
                Golden.MatchPackets($"Packets/InstancedGame/World-Send-{name}", FakeWorld.Drain(player).Concat(FakeWorld.Drain(other)).ToList(),
                    $"InstancedGame 0x10D sent to the two players of a hand-made game, case {name} (InstancedGameGoldenTests).");
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
            }
        }

        /// <summary>
        /// <see cref="InstancedGames.GameInfo"/> (the site's game as values, for the claim packets) writes the claim
        /// record's game block field for field, for a site with a game and for one without.
        /// </summary>
        [Fact]
        public void GameInfo_WritesTheClaimRecordBlock()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            string folder = Path.Combine(AppContext.BaseDirectory, "InstancedGameGoldenData");
            Directory.CreateDirectory(folder);
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            using var tables = new DefinitionsStaticState(typeof(InstancedGames));
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build();
            try
            {
                WorldSession player = world.Session(PlayerGuid, "Gamer");
                WorldSession other = world.Session(OtherGuid, "Rival");
                var rules = new InstancedGames.Rules
                {
                    Id = 2, NameId = 0x10D2, Name = "Deathmatch", TeamCount = 2, MinPlayers = 2, MaxPlayers = 8, Difficulty = 3,
                };
                Call("EnsureLoaded");
                object game = New("Game", ("Guid", GameGuid), ("PropId", 1225u), ("ClaimId", Claim), ("Zone", player.Player.ZoneId),
                    ("Rules", rules), ("State", InstancedGames.StateRunning), ("CustomName", "Arena"));
                Add(game, "Players", New("Participant", ("Session", player), ("Team", 0), ("Slot", 0)));
                Add(game, "Players", New("Participant", ("Session", other), ("Team", 1), ("Slot", 1)));
                ((System.Collections.IDictionary)typeof(InstancedGames).GetField("gamesByClaim", Any).GetValue(null))[Claim] = game;

                // The claim record's game block, field for field: the running game on the site, then a site without one.
                Assert.Equal(ClaimRecordBlock(GameGuid, InstancedGames.StateRunning, true, 0, 2, 2, 3, 8, 0x10D2, "Arena", 2),
                    GamePacketWriter.Build(InstancedGames.GameInfo(Claim).Write));
                Assert.Equal(ClaimRecordBlock(0, InstancedGames.StateNone, false, 0, 0, 0, 0, 0, 0, "", 0),
                    GamePacketWriter.Build(InstancedGames.GameInfo(Claim + 1).Write));
                ClaimsGameInfo onSite = InstancedGames.GameInfo(Claim);
                Assert.Equal(GameGuid, onSite.Game);
                Assert.Equal(InstancedGames.StateRunning, onSite.State);
                Assert.Equal(2u, onSite.Players);
                Assert.Equal(2u, onSite.TeamCount);
                Assert.Equal("Arena", onSite.Name);
                Assert.Equal(0ul, InstancedGames.GameInfo(Claim + 1).Game);
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
            }
        }

        /// <summary>
        /// The site-game block of the claim record written by hand: u64 game, u32 state, bool can join, u32 queued,
        /// u32 min players, u32 players, u32 difficulty, u32 max players, bool (always false), u32 name text, string
        /// name, u32 (always 0), u32 team count.
        /// </summary>
        private static byte[] ClaimRecordBlock(ulong game, uint state, bool canJoin, uint queued, uint minPlayers, uint players,
            uint difficulty, uint maxPlayers, uint nameId, string name, uint teamCount) => GamePacketWriter.Build(w =>
        {
            w.Write(game);
            w.Write(state);
            w.Write(canJoin);
            w.Write(queued);
            w.Write(minPlayers);
            w.Write(players);
            w.Write(difficulty);
            w.Write(maxPlayers);
            w.Write(false);
            w.Write(nameId);
            w.Write(name);
            w.Write(0u);
            w.Write(teamCount);
        });
    }
}
