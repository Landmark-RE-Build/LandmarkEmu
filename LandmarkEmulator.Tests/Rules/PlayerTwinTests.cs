// The Player twins and bridges of rewrite steps P4-P6 (docs/refactor-plan.md, "The Player entity"): the Player-typed
// forms of the collection APIs that the module sweeps of step P5 called. Step P6 deleted the session-typed bridges and
// the collection conversions; these tests guard what is left: the Player lookups, the group sends, and the sweep's
// tables.
namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Guards the end of the twins (<c>// TWIN (P5)</c>) and bridges (<c>// BRIDGE (P6)</c>): the Player lookups answer
    /// the players in the list's order, the group sends queue one packet per player in order, no twin, bridge or collection
    /// conversion is left in the world server, and tools/refactor/player_sweep.txt names every static member of
    /// <see cref="WorldSession"/> and gives each listed one a home that exists (the sweep still reads it for code merged in
    /// from the 0.695 branch).
    /// </summary>
    public class PlayerTwinTests : IDisposable
    {
        private const string Twin = "// TWIN (P5)", Bridge = "// BRIDGE (P6)";

        private readonly FakeWorld world = new();
        private readonly List<WorldSession> entered = new();

        public void Dispose()
        {
            foreach (WorldSession s in entered)
            {
                PlayerManager.PlayersForTests.Remove(s.Player);
                ZoneSessions.Remove(s);
            }
            world.Dispose();
        }

        private Player InWorld(ulong guid, uint zone)
        {
            WorldSession s = world.Session(guid, "Twin" + (guid & 0xFF));
            s.CharacterForTests.ZoneId = zone;
            PlayerManager.PlayersForTests.Add(s.Player);
            ZoneSessions.Add(s);
            entered.Add(s);
            return s.Player;
        }

        [Fact]
        public void TheLookups_AnswerThePlayersInTheListsOrder()
        {
            uint home = TerrainStore.HomeContinent, other = home + 1;
            Player a = InWorld(0x7200_0000_0000_0001, home), b = InWorld(0x7200_0000_0000_0002, other),
                c = InWorld(0x7200_0000_0000_0003, home);

            Assert.Equal(new List<Player> { a, c }, PlayerManager.InZone(home).Where(new[] { a, b, c }.Contains));
            Assert.Equal(new List<Player> { b }, PlayerManager.InZone(other).Where(new[] { a, b, c }.Contains));
            Assert.Equal(new List<Player> { a, c }, PlayerManager.OnHome().Where(new[] { a, b, c }.Contains));
            Assert.Equal(new List<Player> { a, b, c }, PlayerManager.Snapshot().Where(new[] { a, b, c }.Contains));
            Assert.Same(b, PlayerManager.FindByGuid(b.PlayerGuid));
            Assert.Same(c, PlayerManager.FindByGuid(c.PlayerGuid));
            Assert.Null(PlayerManager.FindByGuid(0x7200_0000_0000_00FF));

            // ZoneSessions (Network/) answers the players of its sessions.
            Assert.Equal(new List<Player> { a, b, c }, ZoneSessions.All().Where(new[] { a, b, c }.Contains).OrderBy(p => p.PlayerGuid).ToList());
        }

        [Fact]
        public void SessionGroups_QueueOnePacketPerPlayer_InOrder()
        {
            Player a = InWorld(0x7200_0000_0000_0011, 406), b = InWorld(0x7200_0000_0000_0012, 406),
                alone = InWorld(0x7200_0000_0000_0013, 406);
            // A packet given as bytes (the raw EnqueueToAll(opcode, body) went in rewrite step W3.6: no code sent with it).
            ZonePacket raw = ZonePacket.Of(new RawZoneMessage { Opcode = ZoneMessageOpcode.ChatBase, Body = new byte[] { 1, 2, 3 } });
            var remove = new PlayerUpdateRemovePlayer { Guid = 0x7200_0000_0000_0099 };

            // What one player is sent on its own: the reference for each player of the group.
            alone.Send(raw);
            alone.EnqueueMessage(remove);
            var expected = FakeWorld.Outgoing(alone.Session).Select(m => (m.Opcode, Convert.ToHexString(m.Body))).ToList();
            Assert.Equal(2, expected.Count);
            Assert.Equal((ZoneMessageOpcode.ChatBase, "010203"), expected[0]);

            new[] { a, b }.SendToAll(raw);
            new[] { a, b }.EnqueueToAll(remove);
            foreach (Player p in new[] { a, b })
                Assert.Equal(expected, FakeWorld.Outgoing(p.Session).Select(m => (m.Opcode, Convert.ToHexString(m.Body))));
        }

        [Fact]
        public void NoCollectionConversion_IsLeft()
        {
            // The conversions of the twins and bridges (PlayerBridges: AsPlayers / AsSessions / ToPlayers / ToSessions)
            // went with the bridges in step P6: no extension method of the world server turns one collection into the other.
            var conversions = typeof(WorldSession).Assembly.GetTypes()
                .Where(t => t.IsSealed && t.IsAbstract)
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Where(m => m.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false))
                .Where(m => m.Name is "AsPlayers" or "AsSessions" or "ToPlayers" or "ToSessions")
                .Select(m => $"{m.DeclaringType.FullName}.{m.Name}").ToList();
            Assert.Empty(conversions);
            Assert.Null(typeof(WorldSession).Assembly.GetType("LandmarkEmulator.WorldServer.Game.Entities.PlayerBridges"));
        }

        [Fact]
        public void NoTwinOrBridge_IsLeft()
        {
            var marked = new List<string>();
            foreach (string path in Repo.SourcesUnder("LandmarkEmulator.WorldServer"))
            {
                string[] lines = File.ReadAllLines(Repo.PathOf(path.Split('/')));
                for (int i = 0; i < lines.Length; i++)
                {
                    string mark = lines[i].Contains(Twin) ? Twin : lines[i].Contains(Bridge) ? Bridge : null;
                    if (mark == null)
                        continue;
                    string code = lines[i][..lines[i].IndexOf(mark, StringComparison.Ordinal)].Trim();
                    if (code.Length > 0 && !code.StartsWith("//", StringComparison.Ordinal) && !code.StartsWith("///", StringComparison.Ordinal))
                        marked.Add($"{path}:{i + 1}: {code}");
                }
            }
            Assert.Empty(marked);
        }

        /// <summary>The sweep's tables: [section] → rows of whitespace-separated fields ('#' starts a comment).</summary>
        private static Dictionary<string, List<string[]>> SweepTables()
        {
            var sections = new Dictionary<string, List<string[]>>(StringComparer.Ordinal);
            List<string[]> current = null;
            foreach (string raw in File.ReadAllLines(Repo.PathOf("tools", "refactor", "player_sweep.txt")))
            {
                string line = raw.Split('#')[0].Trim();
                if (line.Length == 0)
                    continue;
                if (line.StartsWith('[') && line.EndsWith(']'))
                    sections[line[1..^1]] = current = new List<string[]>();
                else
                    current!.Add(line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            }
            return sections;
        }

        [Fact]
        public void TheSweepTables_NameNoTwin_AndGiveEveryStaticOfTheSessionAHome()
        {
            Dictionary<string, List<string[]>> tables = SweepTables();
            // Step P6 renamed every twin back to its method's name, so the sweep renames no call any more.
            Assert.Empty(tables["twins"]);
            Assert.All(new[] { "InZonePlayers", "OnHomePlayers", "SnapshotPlayers", "FindPlayer" },
                name => Assert.Null(typeof(PlayerManager).GetMethod(name)));

            // Every public static member the session had (or still has) is listed with the home the sweep writes instead
            // of WorldSession.<member>, and that home exists.
            var rows = tables["statics"].Select(r => (Member: r[0], Home: r[1])).ToList();
            Assert.NotEmpty(rows);
            var members = typeof(WorldSession).GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(x => x is FieldInfo || x is PropertyInfo || x is MethodInfo { IsSpecialName: false })
                .Select(x => x.Name).Distinct().ToList();
            Assert.All(members, name => Assert.True(rows.Any(r => r.Member == name),
                $"WorldSession.{name} has no home in tools/refactor/player_sweep.txt [statics]"));
            Type[] homes = { typeof(Player), typeof(WorldFrame), typeof(WorldEntry) };
            foreach ((string member, string home) in rows)
            {
                string[] parts = home.Split('.');
                Assert.True(parts.Length == 2, $"[statics] {member} {home}: the home is <Class>.<member>");
                Type type = homes.SingleOrDefault(t => t.Name == parts[0]);
                Assert.True(type != null, $"[statics] {member} {home}: {parts[0]} is not one of {string.Join(", ", homes.Select(t => t.Name))}");
                Assert.True(type.GetMember(parts[1], BindingFlags.Public | BindingFlags.Static).Length > 0, $"[statics] {member} {home}: no such static member");
            }
        }
    }
}
