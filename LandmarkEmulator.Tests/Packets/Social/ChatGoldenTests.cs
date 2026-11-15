// ChatGoldenTests.cs: the goldens of Chat 0x13 (u16 sub), recorded on the code before the family got its new-form models
// (rewrite Phase 4 lane L1b, commit A of the per-family recipe, docs/packets/recipe.md): the world's chat and chat rooms,
// the zone's part of a remote social service, and the social service's chat (SocialServer/ChatService).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Chat 0x13 in its three places.
    /// <list type="bullet">
    /// <item><c>World-&lt;script&gt;.txt</c>: the world's chat (Game/Social/Chat.cs, ChatRooms.cs, the in-process social
    /// service) for four players (three on one landscape at 0, 50 and 300 m, one on another), every request fed through the
    /// receive path: <c>Lines</c> (say, shout, emote, party, tells, guild, officer, public channels, server-only channels,
    /// empty and over-long lines, rich text, the flood guard), <c>Rooms</c> (join, leave, passwords, every refusal, the room
    /// cap, room lines) and <c>Malformed</c> (empty, short and unreadable bodies, unknown subs). Each step, then what each
    /// player was sent.</item>
    /// <item><c>Direct.txt</c>: the builders no request reaches, called directly: a creature's say line (near, far, empty,
    /// over-long) and a System channel line.</item>
    /// <item><c>Remote-Offline.txt</c>: the zone's part of a remote social service that is not reachable: room requests
    /// and routed lines answer with the "chat is unavailable" line.</item>
    /// <item><c>Social-Session.txt</c>: the social service's chat (SocialServer/ChatService.cs) end to end on a loopback
    /// port, two characters on one world link: tells, routed channels, General, rooms, an unreadable line. Each step, then
    /// what each connection got (a leave of an unknown room is the barrier after each step).</item>
    /// </list>
    /// </summary>
    public sealed class ChatGoldenTests
    {
        private const uint Zone = 913, OtherZone = 914;   // landscapes no other test uses
        private const ulong Talker = 0x7D80_1301, Near = 0x7D80_1302, Far = 0x7D80_1303, Away = 0x7D80_1304, Ghost = 0x7D80_1399;

        // ------------------------------------------------------------------------------------------------ the world

        public static IEnumerable<object[]> WorldScripts => new[] { "Lines", "Rooms", "Malformed" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(WorldScripts))]
        public void World_Script_MatchesTheGolden(string script)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            var players = new List<(string Label, WorldSession Session)>
            {
                ("A", Session(world, Talker, "Talker", Zone, new Vector3(0, 0, 0))),
                ("B", Session(world, Near, "Neighbour", Zone, new Vector3(50, 0, 0))),
                ("C", Session(world, Far, "Faraway", Zone, new Vector3(300, 0, 0))),
                ("D", Session(world, Away, "Elsewhere", OtherZone, new Vector3(0, 0, 0))),
            };
            var log = new StringBuilder();
            // Guild and officer lines load the guild list from this database on first use; the list is put back afterwards
            // (WorldReset keeps tables loaded from the database), so later tests without a database still find none.
            object guildsBefore = Guilds.GuildsForTests;
            try
            {
                WorldSession a = players[0].Session, b = players[1].Session, c = players[2].Session;
                void Step(string label, WorldSession from, byte[] subAndBody)
                {
                    world.Advance(2000);   // the flood guard's bucket full again
                    FakeWorld.FeedUnchecked(from, ZoneWire.Of(ZoneMessageOpcode.ChatBase, subAndBody));
                    Collect(log, label, players);
                }
                byte[] Trailer(Action<GamePacketWriter> extra = null) => Wire.Write(w =>
                {
                    w.Write(1.5f); w.Write(2.5f); w.Write(3.5f); w.Write(1f);
                    w.Write(0x1122_3344_5566_7788ul);
                    w.Write(7u); w.Write(8u); w.Write(9u);
                    w.Write((byte)1); w.Write((byte)2);
                    extra?.Invoke(w);
                });
                byte[] Line(ushort channel, string message, ulong to = 0, string toName = "", byte[] trailer = null, ushort kind = 0)
                    => Wire.Write(w =>
                    {
                        w.WriteUShort(1);
                        w.WriteUShort(kind);
                        w.WriteUShort(channel);
                        w.Write(0xBAD0_0000ul);   // a sender the client claims: replaced by the real one
                        w.Write(to);
                        Name(w, "Impostor");
                        Name(w, toName);
                        w.Write(message);
                        w.WriteBytes(trailer ?? Trailer());
                    });
                byte[] Join(string room, string password = null, byte[] after = null) => Wire.Write(w =>
                {
                    w.WriteUShort(0x0A);
                    w.Write(room);
                    if (password != null)
                        w.Write(password);
                    if (after != null)
                        w.WriteBytes(after);
                });
                byte[] Leave(string room, bool flag = false, bool withFlag = true) => Wire.Write(w =>
                {
                    w.WriteUShort(0x0C);
                    w.Write(room);
                    if (withFlag)
                        w.Write(flag);
                });
                byte[] RoomTrailer(string room) => Trailer(w => w.Write(room));

                switch (script)
                {
                    case "Lines":
                        Step("say", a, Line(0, "hello near"));
                        Step("shout", a, Line(3, "hello zone"));
                        Step("emote", a, Line(4, "waves"));
                        Step("party, no group", a, Line(8, "group?"));
                        Step("tell by name (trimmed, any case)", a, Line(1, "psst", 0, " neighbour "));
                        Step("tell by guid", a, Line(1, "far psst", Far, "whatever"));
                        Step("tell by an unknown guid and no name", a, Line(1, "ghost?", Ghost, ""));
                        Step("tell to nobody", a, Line(1, "anyone?", 0, "Nobody"));
                        Step("tell kind 2 from the client", a, Line(1, "kind", 0, "Faraway", kind: 2));
                        Step("guild, no guild", a, Line(5, "guild?"));
                        Step("officer, no guild", a, Line(6, "officers?"));
                        Step("public General", a, Line(9, "general line", trailer: Trailer(w => w.WriteUShort(0))));
                        Step("public channel 5", a, Line(9, "channel five", trailer: Trailer(w => w.WriteUShort(5))));
                        Step("public, no channel id", a, Line(9, "no id"));
                        Step("room line, not in the room", a, Line(10, "room?", trailer: RoomTrailer("Den")));
                        Step("server-only channel 7", a, Line(7, "system?"));
                        Step("server-only channel 11", a, Line(11, "error?"));
                        Step("channel 14", a, Line(14, "fourteen"));
                        Step("empty message", a, Line(0, "   "));
                        Step("over-long message", a, Line(0, new string('x', 513)));
                        Step("longest message", a, Line(0, new string('y', 512)));
                        Step("rich text", a, Line(0, "<font color=\"#ff0000\">red</font> [*player*]"));
                        Step("no trailer", a, Line(0, "bare", trailer: Array.Empty<byte>()));
                        Step("say from far", c, Line(0, "from far"));
                        // The flood guard: five lines at once, then the sixth refused with one warning, the seventh silently.
                        for (int i = 1; i <= 7; i++)
                        {
                            FakeWorld.FeedUnchecked(b, ZoneWire.Of(ZoneMessageOpcode.ChatBase, Line(0, $"flood {i}")));
                            Collect(log, $"flood {i}", players);
                        }
                        break;
                    case "Rooms":
                        Step("A joins Den", a, Join("Den", ""));
                        Step("B joins den (any case)", b, Join("den", ""));
                        Step("A in Den", a, Line(10, "hi den", trailer: RoomTrailer("Den")));
                        Step("C in Den, not a member", c, Line(10, "let me in", trailer: RoomTrailer("Den")));
                        Step("A joins Den again", a, Join("Den", ""));
                        Step("C joins 'Vault secret' (password in the name)", c, Join("Vault secret"));
                        Step("B joins Vault, wrong password", b, Join("Vault", "wrong"));
                        Step("B joins Vault", b, Join(" Vault ", " secret "));
                        Step("B joins with no password field and 2 trailing bytes", b, Join("Attic", after: new byte[] { 1, 2 }));
                        Step("A joins a 33-letter name", a, Join(new string('n', 33), ""));
                        Step("A joins an empty name", a, Join("  ", ""));
                        Step("A joins with a 33-letter password", a, Join("Pw", new string('p', 33)));
                        Step("A joins with trailing bytes", a, Join("Porch", "", new byte[] { 9, 9, 9, 9, 9 }));
                        Step("B leaves Den", b, Leave("Den"));
                        Step("C leaves Den, not a member", c, Leave("Den"));
                        Step("C leaves Nowhere", c, Leave("Nowhere"));
                        Step("B leaves Attic without the flag", b, Leave("Attic", withFlag: false));
                        for (int i = 1; i <= 8; i++)
                            Step($"A joins R{i}", a, Join($"R{i}", ""));
                        Step("A joins R9: one room too many", a, Join("R9", ""));
                        Step("A in R8", a, Line(10, "eighth", trailer: RoomTrailer("r8")));
                        Step("A leaves Den", a, Leave("Den", true));
                        Step("A in Den after leaving", a, Line(10, "gone", trailer: RoomTrailer("Den")));
                        Step("room line with an unreadable room name", a, Line(10, "x", trailer: Trailer(w => w.Write(0xFFFF_FFFFu))));
                        break;
                    default:
                        Step("line: empty body", a, Wire.Write(w => w.WriteUShort(1)));
                        Step("line: kind and channel only", a, Wire.Write(w => { w.WriteUShort(1); w.WriteUShort(0); w.WriteUShort(0); }));
                        Step("line: huge message length", a, Wire.Write(w =>
                        {
                            w.WriteUShort(1); w.WriteUShort(0); w.WriteUShort(0); w.Write(0ul); w.Write(0ul);
                            Name(w, ""); Name(w, ""); w.Write(0xFFFF_FFF0u);
                        }));
                        Step("line: name block cut", a, Wire.Write(w =>
                        {
                            w.WriteUShort(1); w.WriteUShort(0); w.WriteUShort(0); w.Write(0ul); w.Write(0ul); w.Write(0u);
                        }));
                        Step("join: empty body", a, Wire.Write(w => w.WriteUShort(0x0A)));
                        Step("join: password length huge", a, Wire.Write(w => { w.WriteUShort(0x0A); w.Write("Den"); w.Write(0xFFFF_FFF0u); }));
                        Step("leave: empty body", a, Wire.Write(w => w.WriteUShort(0x0C)));
                        Step("leave: name cut", a, Wire.Write(w => { w.WriteUShort(0x0C); w.Write(10u); w.Write((byte)'D'); }));
                        Step("sub 2 (server to client only)", a, Wire.Write(w => { w.WriteUShort(2); w.Write(5u); }));
                        Step("sub 0x0B (server to client only)", a, Wire.Write(w => { w.WriteUShort(0x0B); w.Write("Den"); w.Write(1u); }));
                        Step("sub 0x7FFF", a, Wire.Write(w => w.WriteUShort(0x7FFF)));
                        Step("sub cut to one byte", a, new byte[] { 1 });
                        break;
                }
                Golden.MatchText($"Packets/Chat/World-{script}", log.ToString(),
                    "Chat 0x13 fed through the receive path (the world's chat and rooms, the in-process social service): each step, "
                    + "then the packets each player was sent; A Talker at 0 m, B Neighbour at 50 m, C Faraway at 300 m on one landscape, "
                    + "D Elsewhere on another (ChatGoldenTests).");
            }
            finally
            {
                Guilds.GuildsForTests = guildsBefore;
                foreach ((_, WorldSession s) in players)
                    PlayerManager.PlayersForTests.Remove(s.Player);
            }
        }

        [Fact]
        public void World_Direct_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            var players = new List<(string Label, WorldSession Session)>
            {
                ("A", Session(world, Talker, "Talker", Zone, new Vector3(0, 0, 0))),
                ("B", Session(world, Near, "Neighbour", Zone, new Vector3(50, 0, 0))),
                ("C", Session(world, Far, "Faraway", Zone, new Vector3(300, 0, 0))),
                ("D", Session(world, Away, "Elsewhere", OtherZone, new Vector3(0, 0, 0))),
            };
            var log = new StringBuilder();
            try
            {
                Chat.NpcSay(0x7D80_13A0, "Gardener", Zone, new Vector3(10, 0, 0), "Lovely weather.");
                Collect(log, "creature says, near A and B", players);
                Chat.NpcSay(0x7D80_13A1, null, Zone, new Vector3(-0.5f, 1.25f, 2f), new string('z', 520));
                Collect(log, "creature says, no name, over-long", players);
                Chat.NpcSay(0x7D80_13A2, "Mute", Zone, new Vector3(0, 0, 0), " ");
                Collect(log, "creature says nothing", players);
                Chat.SystemChannel(players[0].Session.Player, "Server restarting soon.");
                Collect(log, "System channel line to A", players);
                Chat.SystemChannel(players[1].Session.Player, "");
                Collect(log, "empty System channel line to B", players);
                Golden.MatchText("Packets/Chat/Direct", log.ToString(),
                    "Chat 0x13 builders called directly (the world): each call, then the packets each player was sent (ChatGoldenTests).");
            }
            finally
            {
                foreach ((_, WorldSession s) in players)
                    PlayerManager.PlayersForTests.Remove(s.Player);
            }
        }

        // ------------------------------------------------------------------------------------------------ the remote zone

        [Fact]
        public void Remote_Offline_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = Session(world, Talker, "Talker", Zone, new Vector3(0, 0, 0));
            var players = new List<(string Label, WorldSession Session)> { ("A", player) };
            var log = new StringBuilder();
            var remote = new RemoteSocialService("127.0.0.1:1", 1);   // never started: no link
            try
            {
                RemoteRoom(remote, player, 0x0A, Wire.Write(w => { w.Write("Den"); w.Write(""); }));
                Collect(log, "join Den", players);
                RemoteRoom(remote, player, 0x0A, Wire.Write(w => w.Write("Vault secret")));
                Collect(log, "join 'Vault secret'", players);
                RemoteRoom(remote, player, 0x0C, Wire.Write(w => { w.Write("Den"); w.Write(false); }));
                Collect(log, "leave Den", players);
                remote.RouteChat(player.Player, new ChatLine(0, 5, 0, "", "guild line", new byte[] { 1, 2, 3 }));
                Collect(log, "guild line", players);
                remote.RouteChat(player.Player, new ChatLine(0, 1, Near, "Neighbour", "tell", Array.Empty<byte>()));
                Collect(log, "tell", players);
                Golden.MatchText("Packets/Chat/Remote-Offline", log.ToString(),
                    "The zone's part of a remote social service that cannot be reached: each request, then the packets the player "
                    + "was sent (ChatGoldenTests).");
            }
            finally
            {
                PlayerManager.PlayersForTests.Remove(player.Player);
            }
        }

        // ------------------------------------------------------------------------------------------------ the social service

        [Fact]
        public void SocialService_Session_MatchesTheGolden()
        {
            const ulong Me = 0x7D80_1311, Mate = 0x7D80_1312, Sleeper = 0x7D80_1313;
            var store = new MemorySocialStore();
            store.UpsertCharacter(Me, 40, "Speaker");
            store.UpsertCharacter(Mate, 41, "Listener");
            store.UpsertCharacter(Sleeper, 42, "Sleeper");
            using var social = new SocialEnd(store, (Me, "Speaker"), (Mate, "Listener"));
            var log = new StringBuilder();
            void Step(string label, Action action)
            {
                action();
                foreach ((string who, byte[] packet) in social.Barrier())
                    log.AppendLine($"{label}: {who} {Convert.ToHexString(packet)}");
                log.AppendLine($"{label}: done");
            }
            byte[] Trailer(Action<GamePacketWriter> extra = null) => Wire.Write(w =>
            {
                w.Write(4f); w.Write(5f); w.Write(6f); w.Write(1f);
                w.Write(0ul); w.Write(0u); w.Write(0u); w.Write(uint.MaxValue); w.Write((byte)0); w.Write((byte)0);
                extra?.Invoke(w);
            });
            byte[] Routed(ushort channel, string message, ulong to = 0, string toName = "", byte[] trailer = null, ushort kind = 0)
                => Wire.Write(w =>
                {
                    w.WriteUShort(kind);
                    w.WriteUShort(channel);
                    w.Write(to);
                    w.Write(toName);
                    w.Write(message);
                    w.WriteBytes(trailer ?? Trailer());
                });
            Step("entry", () => { });
            Step("tell by guid", () => social.Chat(0, 1, Routed(1, "hi mate", Mate, "")));
            Step("tell by name", () => social.Chat(0, 1, Routed(1, "hi again", 0, " listener ")));
            Step("tell to an offline character", () => social.Chat(0, 1, Routed(1, "wake up", 0, "Sleeper")));
            Step("tell to nobody", () => social.Chat(0, 1, Routed(1, "hello?", 0, "Nobody")));
            Step("guild, no guild", () => social.Chat(0, 1, Routed(5, "guild?")));
            Step("officer, no guild", () => social.Chat(0, 1, Routed(6, "officers?")));
            Step("party, no group", () => social.Chat(0, 1, Routed(8, "party?")));
            Step("public General", () => social.Chat(0, 1, Routed(9, "general", trailer: Trailer(w => w.WriteUShort(0)))));
            Step("public channel 3", () => social.Chat(0, 1, Routed(9, "three", trailer: Trailer(w => w.WriteUShort(3)))));
            Step("channel 14", () => social.Chat(1, 1, Routed(14, "fourteen")));
            Step("Me joins Den", () => social.Chat(0, 0x0A, Wire.Write(w => { w.Write(" Den "); w.Write(""); })));
            Step("Mate joins den", () => social.Chat(1, 0x0A, Wire.Write(w => w.Write("den"))));
            Step("Mate joins Den again", () => social.Chat(1, 0x0A, Wire.Write(w => { w.Write("Den"); w.Write(""); })));
            Step("Me in Den", () => social.Chat(0, 1, Routed(10, "den line", trailer: Trailer(w => w.Write("Den")))));
            Step("Me joins 'Vault secret'", () => social.Chat(0, 0x0A, Wire.Write(w => w.Write("Vault secret"))));
            Step("Mate joins Vault, wrong password", () => social.Chat(1, 0x0A, Wire.Write(w => { w.Write("Vault"); w.Write("nope"); })));
            Step("Mate joins a 33-letter name", () => social.Chat(1, 0x0A, Wire.Write(w => { w.Write(new string('n', 33)); w.Write(""); })));
            Step("Mate joins with a 33-letter password", () => social.Chat(1, 0x0A, Wire.Write(w => { w.Write("Pw"); w.Write(new string('p', 33)); })));
            Step("Mate leaves Den", () => social.Chat(1, 0x0C, Wire.Write(w => { w.Write("Den"); w.Write(false); })));
            Step("Mate leaves Den again", () => social.Chat(1, 0x0C, Wire.Write(w => w.Write("Den"))));
            Step("Mate leaves General", () => social.Command(1, 0x23, Wire.Write(w => w.Write("general"))));
            Step("public General without Mate", () => social.Chat(0, 1, Routed(9, "general 2", trailer: Trailer(w => w.WriteUShort(0)))));
            Step("Mate speaks in General after leaving", () => social.Chat(1, 1, Routed(9, "me too", trailer: Trailer(w => w.WriteUShort(0)))));
            Step("Mate joins General", () => social.Command(1, 0x22, Wire.Write(w => w.Write("General"))));
            Step("unreadable routed line", () => social.Chat(0, 1, new byte[] { 0, 0, 1 }));
            Step("unreadable join", () => social.Chat(0, 0x0A, new byte[] { 5, 0, 0, 0 }));
            Step("join, empty body", () => social.Chat(0, 0x0A, Array.Empty<byte>()));
            Golden.MatchText("Packets/Chat/Social-Session", log.ToString(),
                "The social service's chat for two characters on one world link (M Speaker, L Listener): each request, then the "
                + "packets each connection got, up to the barrier's answer (a leave of an unknown room; ChatGoldenTests).");
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static WorldSession Session(FakeWorld world, ulong guid, string name, uint zone, Vector3 position)
        {
            WorldSession s = world.Session(guid, name, FakeWorld.Item(3253));
            s.CharacterForTests.ZoneId = zone;
            s.Player.LoadingScreenDown = true;
            s.LastPositionForTests = position;
            PlayerManager.PlayersForTests.Add(s.Player);
            FakeWorld.Drain(s);
            return s;
        }

        private static void Collect(StringBuilder log, string label, List<(string Label, WorldSession Session)> players)
        {
            log.AppendLine($"{label}:");
            foreach ((string who, WorldSession s) in players)
                foreach (byte[] packet in FakeWorld.Drain(s))
                    log.AppendLine($"  {who} {Convert.ToHexString(packet)}");
        }

        /// <summary>
        /// A room request (Chat 0x13 sub 0x0A / 0x0C, the body after the sub) handed to the zone's part of a remote social
        /// service, as the world's chat handler does it: the sub's model read (a body it does not read never arrives) and
        /// RemoteSocialService's call for it.
        /// </summary>
        private static void RemoteRoom(RemoteSocialService remote, WorldSession session, ushort sub, byte[] body)
        {
            if (sub == ChatSub.JoinRoomRequest)
            {
                if (ZoneMessage.TryRead(body, out PlayerPublicChatJoinRoomRequest join))
                    remote.ChatJoinRoom(session.Player, join);
            }
            else if (ZoneMessage.TryRead(body, out PlayerPublicChatLeaveRoomRequest leave))
                remote.ChatLeaveRoom(session.Player, leave);
        }

        private static void Name(GamePacketWriter w, string first)
        {
            w.Write(0u);
            w.Write(0u);
            w.Write(0u);
            w.Write(first);
            w.Write("");
        }

        /// <summary>
        /// A social hub on a loopback port and one world link with two characters on it (as MailGoldenTests' SocialEnd):
        /// what reaches each character's connection, in order. GuildGoldenTests uses it too.
        /// </summary>
        internal sealed class SocialEnd : IDisposable
        {
            private readonly SocialHub hub;
            private readonly InternalLink link;
            private readonly BlockingCollection<(string, byte[])> client = new();
            private readonly (ulong Guid, string Name)[] characters;
            private int barriers;

            private static ulong ConnectionOf(int index) => 0x5EED_1300ul + (ulong)index;

            public SocialEnd(ISocialStore store, params (ulong Guid, string Name)[] characters)
            {
                this.characters = characters;
                hub = new SocialHub(store, IPAddress.Loopback, 0, TimeSpan.Zero);
                hub.Start();
                var tcp = new TcpClient();
                tcp.Connect(IPAddress.Loopback, hub.Port);
                link = new InternalLink(tcp);
                string Who(ulong connection) => connection == ConnectionOf(0) ? "M" : connection == ConnectionOf(1) ? "L"
                    : connection == ConnectionOf(2) ? "T" : null;
                link.Received += (_, m) =>
                {
                    switch (m)
                    {
                        case TunnelToExternal one when Who(one.Destination.ConnectionId) is string who:
                            client.Add((who, one.Packet));
                            break;
                        case TunnelToExternalList many:
                            foreach (var d in many.Destinations)
                                if (Who(d.ConnectionId) is string each)
                                    client.Add((each, many.Packet));
                            break;
                    }
                };
                link.Start();
                link.Send(new PresenceSnapshot
                {
                    WorldId = 1,
                    Characters = characters.Select((c, i) => new CharacterPresence(ConnectionOf(i), c.Guid, 50 + (ulong)i, c.Name, 1, 5, "0.695")).ToArray()
                }.ToPacket());
            }

            /// <summary>Hands a ChatBase request on, as a world does (ClientRequestForward, family 0x13).</summary>
            public void Chat(int character, uint sub, byte[] body) => Forward(character, SocialMessages.ChatFamily, sub, body);

            /// <summary>Hands a Command request on (ChatChannelOn / Off), as a world does.</summary>
            public void Command(int character, uint sub, byte[] body) => Forward(character, SocialMessages.CommandFamily, sub, body);

            /// <summary>Hands a request of any family on, as a world does (ClientRequestForward).</summary>
            public void Forward(int character, ushort family, uint sub, byte[] body)
                => link.Send(new ClientRequestForward
                {
                    Family = family, Sub = sub, ConnectionId = ConnectionOf(character), CharacterGuid = characters[character].Guid, Body = body
                }.ToPacket());

            /// <summary>
            /// Leaves an unknown room as the first character and returns every packet the connections got up to and
            /// including its answer (LeaveRoomResponse 22 with that room): everything the requests before it caused.
            /// </summary>
            public List<(string, byte[])> Barrier()
            {
                string room = $"barrier-{++barriers}";
                byte[] marker = Wire.Write(w => { w.WriteUShort(0x0D); w.Write(room); w.Write(22u); });
                Chat(0, 0x0C, Wire.Write(w => { w.Write(room); w.Write(false); }));
                var got = new List<(string, byte[])>();
                DateTime until = DateTime.UtcNow.AddSeconds(20);
                while (DateTime.UtcNow < until)
                    if (client.TryTake(out (string Who, byte[] Packet) item, 50))
                    {
                        if (item.Who == "M" && item.Packet.AsSpan().IndexOf(marker) >= 0)
                            return got;
                        got.Add(item);
                    }
                throw new XunitException($"no answer to barrier {room} within 20 s");
            }

            public void Dispose()
            {
                link.Close();
                hub.Dispose();
            }
        }
    }
}
