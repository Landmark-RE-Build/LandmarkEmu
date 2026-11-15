// ZoneInGoldenTests.cs: the send-site goldens of the zone-in families lane L12 owns (rewrite Phase 4 lane L12, commit A
// of the per-family recipe, docs/packets/recipe.md): what Game/Sessions/ZoneIn sends at ClientIsReady (the first one and
// the end of a re-zone) and the Activity 0xA0 request answers, recorded on the code before the families got their models.

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The zone-in sends of lane L12's families for the fixture Alpha in a <see cref="PlayerGoldenWorld"/> (manual clock,
    /// seeded random numbers, an empty database), each family's packets in its own golden folder, as whole wire packets in
    /// the order they were queued:
    /// <list type="bullet">
    ///   <item><c>&lt;Family&gt;/World-ZoneIn.hex</c>: the first ClientIsReady (<see cref="ZoneIn.ClientIsReady"/>):
    ///     QuickChat 0x46, ActivityManager 0x8F, Loadouts 0xBD, ZoneDoneSendingInitialData 0x11, Experience 0xBE,
    ///     ZoneCoordinateInfo 0x12, WorldDisplayInfo 0x59, ClientSettings 0xE9, Activity 0xA0; ClientUpdate 0x29 subs 0x1B /
    ///     0x1F / 0x26 in <c>ClientUpdate/L12-ZoneIn.hex</c> and PlayerUpdate 0x26 sub 0x1F in
    ///     <c>PlayerUpdate/L12-ZoneIn.hex</c> (folders other lanes share). ArtDataTintDefinitionManagerData 0x116 (735 KB)
    ///     is pinned by its length and SHA-256 (<c>ArtDataTintDefinitionManagerData/World-ZoneIn.txt</c>); the login burst
    ///     golden (Player/LoginBurst) holds its bytes.</item>
    ///   <item><c>ZoneDoneSendingInitialData/World-Rezone.hex</c>, <c>ClientUpdate/L12-Rezone.hex</c>: a ClientIsReady
    ///     after the first (the end of a re-zone, <c>FinishZoneIn</c>).</item>
    ///   <item><c>Activity/World-Request-&lt;case&gt;.hex</c>: what the player is sent for ActivityBase 0xA0 requests fed
    ///     through the receive path: the list refresh (group 1 kind 4), a join request (kind 2), a group byte alone, an
    ///     empty body, another group.</item>
    /// </list>
    /// </summary>
    public sealed class ZoneInGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        /// <summary>The u16 base of a whole wire packet.</summary>
        private static int BaseOf(byte[] p) => p[0] | p[1] << 8;

        /// <summary>The packets of family <paramref name="family"/> (and, when given, the u16 / u32 sub <paramref name="subs"/>).</summary>
        private static List<byte[]> Of(List<byte[]> packets, int family, params int[] subs)
            => packets.Where(p => BaseOf(p) == family && (subs.Length == 0 || p.Length >= 4 && subs.Contains(p[2] | p[3] << 8))).ToList();

        private static (List<byte[]> First, List<byte[]> Rezone) ZoneInTwice()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.LoggedIn(PlayerGoldenWorld.Alpha);
            ZoneIn.ClientIsReady(player.Player);
            List<byte[]> first = FakeWorld.Drain(player);
            ZoneIn.ClientIsReady(player.Player);
            List<byte[]> rezone = FakeWorld.Drain(player);
            return (first, rezone);
        }

        [Fact]
        public void World_ZoneIn_MatchesTheGoldens()
        {
            (List<byte[]> first, List<byte[]> rezone) = ZoneInTwice();
            (List<byte[]> again, List<byte[]> rezoneAgain) = ZoneInTwice();
            Assert.Equal(first.Select(Convert.ToHexString), again.Select(Convert.ToHexString));
            Assert.Equal(rezone.Select(Convert.ToHexString), rezoneAgain.Select(Convert.ToHexString));

            const string Why = "the first ClientIsReady (ZoneIn.ClientIsReady), this family's packets in queue order (ZoneInGoldenTests).";
            void Family(string folder, int family)
            {
                List<byte[]> packets = Of(first, family);
                Assert.NotEmpty(packets);
                Golden.MatchPackets($"Packets/{folder}/World-ZoneIn", packets, $"{folder} 0x{family:X}: {Why}");
            }
            Family("QuickChat", 0x46);
            Family("ActivityManager", 0x8F);
            Family("Loadouts", 0xBD);
            Family("ZoneDoneSendingInitialData", 0x11);
            Family("Experience", 0xBE);
            Family("ZoneCoordinateInfo", 0x12);
            Family("WorldDisplayInfo", 0x59);
            Family("ClientSettings", 0xE9);
            Family("Activity", 0xA0);
            Golden.MatchPackets("Packets/ClientUpdate/L12-ZoneIn", Of(first, 0x29, 0x1B, 0x1F, 0x26),
                $"ClientUpdate 0x29 subs 0x1B / 0x1F / 0x26 (lane L12's slice): {Why}");
            Golden.MatchPackets("Packets/PlayerUpdate/L12-ZoneIn", Of(first, 0x26, 0x1F),
                $"PlayerUpdate 0x26 sub 0x1F EffectTagCompositeEffectsEnable (lane L12's slice): {Why}");

            List<byte[]> tints = Of(first, 0x116);
            Assert.Single(tints);
            Golden.MatchText("Packets/ArtDataTintDefinitionManagerData/World-ZoneIn",
                $"length {tints[0].Length}\nsha256 {Convert.ToHexString(SHA256.HashData(tints[0]))}\nhead {Convert.ToHexString(tints[0].AsSpan(0, 16))}\n",
                "ArtDataTintDefinitionManagerData 0x116 at the first ClientIsReady, by length, hash and first bytes (ZoneInGoldenTests).");

            const string RezoneWhy = "a second ClientIsReady, the end of a re-zone (ZoneIn.FinishZoneIn), this family's packets (ZoneInGoldenTests).";
            Golden.MatchPackets("Packets/ZoneDoneSendingInitialData/World-Rezone", Of(rezone, 0x11), $"ZoneDoneSendingInitialData 0x11: {RezoneWhy}");
            Golden.MatchPackets("Packets/ClientUpdate/L12-Rezone", Of(rezone, 0x29, 0x1B, 0x1F, 0x26), $"ClientUpdate 0x29 (lane L12's slice): {RezoneWhy}");
        }

        public static IEnumerable<object[]> ActivityRequests => new[]
        {
            new object[] { "Refresh", "0104" },
            new object[] { "Join", "0102" + "07000000" + "01000000" },
            new object[] { "RefreshLong", "010400ff" },
            new object[] { "GroupOnly", "01" },
            new object[] { "Empty", "" },
            new object[] { "OtherGroup", "0204" },
        };

        [Theory]
        [MemberData(nameof(ActivityRequests))]
        public void World_ActivityRequest_MatchesTheGolden(string name, string hex)
        {
            using var world = new PlayerGoldenWorld();
            WorldSession player = world.InWorld(PlayerGoldenWorld.Alpha);
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.ActivityBase, Convert.FromHexString(hex)));
            Golden.MatchPackets($"Packets/Activity/World-Request-{name}", FakeWorld.Drain(player),
                "ActivityBase 0xA0 fed through the receive path: what the player is sent (ZoneInGoldenTests).");
        }
    }
}
