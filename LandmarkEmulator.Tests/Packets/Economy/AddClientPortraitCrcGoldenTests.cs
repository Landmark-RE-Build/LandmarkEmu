// AddClientPortraitCrcGoldenTests.cs: the request goldens of AddClientPortraitCrc 0x75 (no sub, C→S), recorded on the
// code before the family got its new-form model (rewrite Phase 4 lane L8, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// AddClientPortraitCrc 0x75 {u32 CRC-32 of portrait.png} fed through the receive path: nothing is answered, the
    /// checksum is kept for the character's upload check (<see cref="Portraits.Announce"/>). Each
    /// <c>Golden/Packets/AddClientPortraitCrc/World-Request-&lt;case&gt;.txt</c> records what the player was sent and the
    /// announced checksums afterwards: a full body, an over-long one, a short one (read as 0) and an empty one.
    /// </summary>
    public sealed class AddClientPortraitCrcGoldenTests
    {
        private const ulong Guid = 0x7D80_0001;

        public static IEnumerable<object[]> Requests => new[] { "Crc", "Trailing", "Short", "Empty" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Painter");
            byte[] body = name switch
            {
                "Crc" => BitConverter.GetBytes(0xCAFE_F00Du),
                "Trailing" => BitConverter.GetBytes(0x1234_5678u).Concat(new byte[] { 9, 9 }).ToArray(),
                "Short" => new byte[] { 0xAB, 0xCD },
                _ => Array.Empty<byte>(),
            };
            byte[] wire = ZoneWire.Of(ZoneMessageOpcode.AddClientPortraitCrc, body);
            if (name == "Crc")
                FakeWorld.Feed(player, wire);
            else
                FakeWorld.FeedUnchecked(player, wire);
            List<byte[]> sent = FakeWorld.Drain(player);
            var announced = (Dictionary<ulong, uint>)typeof(Portraits).GetField("announced", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null);
            string text = $"sent {sent.Count} packet(s)\n" + (announced.Count == 0 ? "announced: none\n"
                : string.Concat(announced.OrderBy(kv => kv.Key).Select(kv => $"announced {kv.Key:X}: {kv.Value:X8}\n")));
            Golden.MatchText($"Packets/AddClientPortraitCrc/World-Request-{name}", text,
                "AddClientPortraitCrc 0x75 fed through the receive path: packets sent and the checksums kept (AddClientPortraitCrcGoldenTests).");
        }
    }
}
