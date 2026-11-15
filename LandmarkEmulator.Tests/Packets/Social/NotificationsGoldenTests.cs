// NotificationsGoldenTests.cs: the request goldens of Notifications 0x01 (u32 sub, C→S), recorded on the code before the
// family got its new-form models (rewrite Phase 4 lane L1b, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Notifications 0x01 fed through the receive path: the server answers none of the Game Action Queue's requests (each
    /// is logged with its body; the sub sweep pins the log levels). Each
    /// <c>Golden/Packets/Notifications/World-Request-&lt;case&gt;.hex</c> records the packets the player was sent.
    /// </summary>
    public sealed class NotificationsGoldenTests
    {
        private const ulong Guid = 0x7D80_0011;

        public static IEnumerable<object[]> Requests => new[]
        {
            "List", "Add", "Update", "UpdateTrailing", "UpdateShort", "UpdateEmpty", "OtherSub", "ShortSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Queued");
            FakeWorld.Drain(player);
            byte[] update = Wire.Write(w => { w.Write(0x1122334455667788ul); w.Write(4u); });
            byte[] body = name switch
            {
                "List" => Sub(1, Array.Empty<byte>()),
                "Add" => Sub(2, new byte[] { 1, 2, 3, 4, 5 }),
                "Update" => Sub(3, update),
                "UpdateTrailing" => Sub(3, update.Concat(new byte[] { 9, 9 }).ToArray()),
                "UpdateShort" => Sub(3, new byte[] { 1, 2, 3 }),
                "UpdateEmpty" => Sub(3, Array.Empty<byte>()),
                "OtherSub" => Sub(9, new byte[] { 7 }),
                _ => new byte[] { 3, 0 },
            };
            byte[] wire = ZoneWire.Of(ZoneMessageOpcode.Notifications, body);
            if (name == "ShortSub")
                FakeWorld.FeedUnchecked(player, wire);
            else
                FakeWorld.Feed(player, wire);
            Golden.MatchPackets($"Packets/Notifications/World-Request-{name}", FakeWorld.Drain(player),
                "Notifications 0x01 fed through the receive path: the packets the player was sent (NotificationsGoldenTests).");
        }

        private static byte[] Sub(uint sub, byte[] rest) => BitConverter.GetBytes(sub).Concat(rest).ToArray();
    }
}
