// ServerNoticeGoldenTests.cs: the send-site goldens of the operations notices lane L12 owns (rewrite Phase 4 lane L12,
// commit A of the per-family recipe, docs/packets/recipe.md): MOTD 0x5A, ClientKickedFromServer 0x53,
// ClientPendingKickFromServer 0x65, WorldShutdownNotice 0x5F, Broadcast 0x4F and the HudManager 0xDC right-click menu
// answers, recorded on the code before the families got their models.

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The operations notices for the fixture Alpha in a <see cref="PlayerGoldenWorld"/>, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>MOTD/World-&lt;case&gt;.hex</c>: PlayerManager's once-per-login message of the day (the default subject
    ///     and body, a subject alone, both empty: nothing), sent twice (the second is not sent).</item>
    ///   <item><c>ClientKickedFromServer/World.hex</c>: <see cref="Kicks.KickNow"/> with a short, an empty and an over-long
    ///     message (cut to 127 bytes).</item>
    ///   <item><c>ClientPendingKickFromServer/World.hex</c>: <see cref="Kicks.SendPendingPacketTo"/> (30 s, 0 s, a negative
    ///     count) and a timed <see cref="Kicks.Kick"/>'s first warning (the readable line and the 0x65).</item>
    ///   <item><c>WorldShutdownNotice/World.hex</c>: Shutdown's warning step to everyone online (600 s with a text, the
    ///     kick-warning step at 30 s, 0 s without a text).</item>
    ///   <item><c>Broadcast/World.hex</c>: <see cref="Broadcasts.Send"/> (system, plain with a sender, zone, world, an
    ///     over-long text) and <see cref="Broadcasts.ToEveryone"/>.</item>
    ///   <item><c>HudManager/World-&lt;case&gt;.hex</c>: HudManagerBase requests fed through the receive path: a radial menu
    ///     request for a world target nobody is, for a chat tab, for a friend; a short request; another sub.</item>
    /// </list>
    /// </summary>
    public sealed class ServerNoticeGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        private static void Invoke(Type type, string method, params object[] arguments)
            => Private.Call(type, method, arguments);   // converts a session argument to its Player (the swept methods)

        public static IEnumerable<object[]> MotdCases => new[] { "Default", "SubjectOnly", "Empty" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(MotdCases))]
        public void World_Motd_MatchesTheGolden(string name)
        {
            using var world = new PlayerGoldenWorld(config =>
            {
                if (name == "SubjectOnly")
                    config.MotdBody = "";
                if (name == "Empty")
                {
                    config.MotdSubject = "";
                    config.MotdBody = "";
                }
            });
            WorldSession player = world.LoggedIn(PlayerGoldenWorld.Alpha);
            Invoke(typeof(PlayerManager), "SendMotd", player);
            Invoke(typeof(PlayerManager), "SendMotd", player);
            Golden.MatchPackets($"Packets/MOTD/World-{name}", FakeWorld.Drain(player),
                "MOTD 0x5A: PlayerManager.SendMotd twice in one login (ServerNoticeGoldenTests).");
        }

        [Fact]
        public void World_Kicks_MatchTheGoldens()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.LoggedIn(PlayerGoldenWorld.Alpha);
            Kicks.KickNow(player.Player, "Bye");
            Kicks.KickNow(player.Player, "");
            Kicks.KickNow(player.Player, new string('x', 300));
            Golden.MatchPackets("Packets/ClientKickedFromServer/World", FakeWorld.Drain(player),
                "ClientKickedFromServer 0x53: Kicks.KickNow (short, empty, over-long) (ServerNoticeGoldenTests).");

            WorldSession other = world.LoggedIn(PlayerGoldenWorld.Bravo);
            Kicks.SendPendingPacketTo(other.Player, "Be nice", 30);
            Kicks.SendPendingPacketTo(other.Player, "", 0);
            Kicks.SendPendingPacketTo(other.Player, "Grüße", -5);
            Kicks.Kick(other.Player, 20, "Server maintenance");
            Kicks.Cancel(other.Player);
            Golden.MatchPackets("Packets/ClientPendingKickFromServer/World", FakeWorld.Drain(other),
                "ClientPendingKickFromServer 0x65: Kicks.SendPendingPacketTo and a timed Kick's first warning (ServerNoticeGoldenTests).");
        }

        [Fact]
        public void World_ShutdownNotice_MatchesTheGolden()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.InWorld(PlayerGoldenWorld.Alpha);
            Invoke(typeof(Shutdown), "Broadcast", 600, "Restart for the update");
            Invoke(typeof(Shutdown), "Broadcast", 30, "");
            Invoke(typeof(Shutdown), "Broadcast", 0, null);
            Golden.MatchPackets("Packets/WorldShutdownNotice/World", FakeWorld.Drain(player),
                "WorldShutdownNotice 0x5F (and the kick warning's 0x65): Shutdown's warning steps to everyone online (ServerNoticeGoldenTests).");
        }

        [Fact]
        public void World_Broadcasts_MatchTheGolden()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.InWorld(PlayerGoldenWorld.Alpha);
            Broadcasts.Send(new[] { player.Player }, "Restart soon");
            Broadcasts.Send(new[] { player.Player }, "hi", Broadcasts.Plain, "Ann");
            Broadcasts.Send(new[] { player.Player }, "zone line", Broadcasts.ZoneKind);
            Broadcasts.Send(new[] { player.Player, null }, "world line", Broadcasts.WorldKind, null);
            Broadcasts.Send(new[] { player.Player }, new string('y', 300));
            Broadcasts.ToEveryone("Everyone");
            Golden.MatchPackets("Packets/Broadcast/World", FakeWorld.Drain(player),
                "Broadcast 0x4F: Broadcasts.Send and ToEveryone (ServerNoticeGoldenTests).");
        }

        public static IEnumerable<object[]> HudRequests => new[]
        {
            new object[] { "World", "01" + "EFCDAB8967452301" + "01000000" },
            new object[] { "ChatTab", "01" + "0000000000000000" + "06000000" },
            new object[] { "Friend", "01" + "0100000000000000" + "02000000" },
            new object[] { "Long", "01" + "EFCDAB8967452301" + "01000000" + "FF" },
            new object[] { "Short", "01" + "EFCDAB89" },
            new object[] { "OtherSub", "03" + "EFCDAB8967452301" + "01000000" },
        };

        [Theory]
        [MemberData(nameof(HudRequests))]
        public void World_HudManagerRequest_MatchesTheGolden(string name, string hex)
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.InWorld(PlayerGoldenWorld.Alpha);
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.HudManagerBase, Convert.FromHexString(hex)));
            Golden.MatchPackets($"Packets/HudManager/World-{name}", FakeWorld.Drain(player),
                "HudManagerBase 0xDC fed through the receive path: what the player is sent (ServerNoticeGoldenTests).");
        }
    }
}
