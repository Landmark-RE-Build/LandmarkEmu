// ClientStateGoldenTests.cs: request goldens of the client-state families lane L12 owns (rewrite Phase 4 lane L12,
// commit A of the per-family recipe, docs/packets/recipe.md): the Ui 0x32 events, the HudManager-free reports the
// client sends about itself, and the admin monitor's page 28 (ProceduralDataMonitor 0x109 -> 0x10A), recorded on the
// code before the families got their models.

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Client requests of lane L12's client-state families fed through the receive path, and what the player is sent,
    /// as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Ui/World-&lt;case&gt;.hex</c>: UiBase 0x32 requests for the fixture Alpha in the world: UI events 0x1A
    ///     (the inventory opened), 12, 0x10 and an event nobody counts, an event with a trailing byte, a short event
    ///     (3 bytes), the sub alone, and another sub.</item>
    ///   <item><c>ProceduralDataMonitorUpdateResponse/World-&lt;case&gt;.hex</c>: ProceduralDataMonitorUpdateRequest 0x109
    ///     from the admin Charlie (answered with 0x10A once, a second request inside the interval is not), with a
    ///     trailing byte, and from the non-admin Alpha (refused, nothing sent).</item>
    /// </list>
    /// </summary>
    public sealed class ClientStateGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        public static IEnumerable<object[]> UiRequests => new[]
        {
            new object[] { "Inventory", "17" + "1A000000" },
            new object[] { "Event12", "17" + "0C000000" },
            new object[] { "Event16", "17" + "10000000" },
            new object[] { "Unknown", "17" + "EFBEADDE" },
            new object[] { "Long", "17" + "1A000000" + "FF" },
            new object[] { "Short", "17" + "1A0000" },
            new object[] { "SubOnly", "17" },
            new object[] { "OtherSub", "06" + "1A000000" },
        };

        [Theory]
        [MemberData(nameof(UiRequests))]
        public void World_UiRequest_MatchesTheGolden(string name, string hex)
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.InWorld(PlayerGoldenWorld.Alpha);
            FakeWorld.Drain(player);
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.UiBase, Convert.FromHexString(hex)));
            Golden.MatchPackets($"Packets/Ui/World-{name}", FakeWorld.Drain(player),
                "UiBase 0x32 fed through the receive path: what the player is sent (ClientStateGoldenTests).");
        }

        public static IEnumerable<object[]> MonitorCases => new[] { "Admin", "AdminLong", "NotAdmin" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(MonitorCases))]
        public void World_ProceduralMonitorRequest_MatchesTheGolden(string name)
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.InWorld(name == "NotAdmin" ? PlayerGoldenWorld.Alpha : PlayerGoldenWorld.Charlie);
            FakeWorld.Drain(player);
            byte[] body = name == "AdminLong" ? new byte[] { 0xFF } : Array.Empty<byte>();
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.ProceduralDataMonitorUpdateRequest, body));
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.ProceduralDataMonitorUpdateRequest, body));
            Golden.MatchPackets($"Packets/ProceduralDataMonitorUpdateResponse/World-{name}", FakeWorld.Drain(player),
                "ProceduralDataMonitorUpdateRequest 0x109 fed twice through the receive path: what the player is sent "
                + "(ClientStateGoldenTests).");
        }
    }
}
