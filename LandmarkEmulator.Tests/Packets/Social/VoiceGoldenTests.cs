// VoiceGoldenTests.cs: the request goldens of Voice 0xB9 (u8 sub; the client's only request is sub 6), recorded on the
// code before the family got its new-form models (rewrite Phase 4 lane L1b, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Voice 0xB9 fed through the receive path. The server has no voice service: VoiceRequestCustomChannel (sub 6,
    /// {string room, string password}) gets one system line per session, every other sub is counted unanswered. Each
    /// <c>Golden/Packets/Voice/World-Request-&lt;case&gt;.hex</c> records the packets the player was sent.
    /// </summary>
    public sealed class VoiceGoldenTests
    {
        private const ulong Guid = 0x7D80_0B91;

        public static IEnumerable<object[]> Requests => new[]
        {
            "Custom", "CustomTwice", "CustomNoPassword", "CustomTrailing", "CustomShort", "CustomEmpty", "CustomBadString",
            "OtherSub", "OnlyTheBase",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Talker");
            byte[] custom = Wire.Write(w => { w.Write("Room"); w.Write("secret"); });
            (byte[] body, bool handled, int times) = name switch
            {
                "Custom" => (Sub(6, custom), true, 1),
                "CustomTwice" => (Sub(6, custom), true, 2),
                "CustomNoPassword" => (Sub(6, Wire.Write(w => { w.Write("Room"); w.Write(""); })), true, 1),
                "CustomTrailing" => (Sub(6, custom.Concat(new byte[] { 1, 2, 3 }).ToArray()), true, 1),
                "CustomShort" => (Sub(6, new byte[] { 1, 0, 0 }), true, 1),
                "CustomEmpty" => (Sub(6, Array.Empty<byte>()), true, 1),
                "CustomBadString" => (Sub(6, Enumerable.Repeat((byte)0xFF, 12).ToArray()), false, 1),
                "OtherSub" => (Sub(2, new byte[] { 7 }), true, 1),
                _ => (Array.Empty<byte>(), false, 1),
            };
            byte[] wire = ZoneWire.Of(ZoneMessageOpcode.VoiceBase, body);
            for (int i = 0; i < times; i++)
            {
                if (handled)
                    FakeWorld.Feed(player, wire);
                else
                    FakeWorld.FeedUnchecked(player, wire);
            }
            Golden.MatchPackets($"Packets/Voice/World-Request-{name}", FakeWorld.Drain(player),
                "Voice 0xB9 fed through the receive path: the packets the player was sent (VoiceGoldenTests).");
        }

        private static byte[] Sub(byte sub, byte[] rest) => new[] { sub }.Concat(rest).ToArray();
    }
}
