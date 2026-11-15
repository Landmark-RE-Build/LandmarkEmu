// CorrectNpcHeightsGoldenTests.cs: the request goldens of PacketCorrectNpcHeights 0x114 (no sub, C→S), recorded on the
// code before the family moved onto its model (rewrite Phase 4 lane L10, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// CorrectNpcHeights 0x114 {u32 game time, u32 n, n × u64 guid, u32 m, m × f32 height}: what the model reads from each
    /// body (<c>Golden/Packets/CorrectNpcHeights/Read.txt</c>: the fields, the bytes left, or the exception) and what the
    /// player is sent when the body goes through the receive path (<c>World-Request-&lt;case&gt;.hex</c>; nothing, the
    /// handler only moves creatures the player sees). Cases: one entry, two, none, guids without heights, a count larger
    /// than the guids that follow, an over-long body, a short and an empty one.
    /// </summary>
    public sealed class CorrectNpcHeightsGoldenTests
    {
        private static readonly (string Name, string Hex)[] Bodies =
        {
            ("One", "10270000" + "01000000" + "0100000000005050" + "01000000" + "0000C842"),
            ("Two", "10270000" + "02000000" + "0100000000005050" + "0200000000005050" + "02000000" + "0000C842" + "00004843"),
            ("None", "10270000" + "00000000" + "00000000"),
            ("GuidsOnly", "10270000" + "01000000" + "0100000000005050" + "00000000"),
            ("CountPastGuids", "10270000" + "03000000" + "0100000000005050" + "01000000" + "0000C842"),
            ("Trailing", "10270000" + "00000000" + "00000000" + "EEEEEEEE"),
            ("Short", "10270000" + "01000000"),
            ("Empty", ""),
        };

        public static IEnumerable<object[]> Requests => Bodies.Select(b => new object[] { b.Name, b.Hex });

        [Fact]
        public void Read_MatchesTheGolden()
        {
            var text = new StringBuilder();
            foreach ((string name, string hex) in Bodies)
            {
                var model = new CorrectNpcHeights();
                var reader = new GamePacketReader(Convert.FromHexString(hex));
                try
                {
                    ((IReadable)model).Read(reader);
                    text.Append($"{name}: time {model.GameTime}, guids [{string.Join(", ", model.Guids.Select(g => $"0x{g:X}"))}], "
                        + $"heights [{string.Join(", ", model.Heights.Select(h => h.ToString("R", CultureInfo.InvariantCulture)))}], "
                        + $"left {reader.BytesRemaining}\n");
                }
                catch (Exception e)
                {
                    text.Append($"{name}: thrown {e.GetType().Name}\n");
                }
            }
            Golden.MatchText("Packets/CorrectNpcHeights/Read", text.ToString(),
                "CorrectNpcHeights 0x114: what the model reads from each body (CorrectNpcHeightsGoldenTests).");
        }

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name, string hex)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(0x7D80_0401, "Surveyor");
            FakeWorld.FeedUnchecked(player, new byte[] { 0x14, 0x01 }.Concat(Convert.FromHexString(hex)).ToArray());
            Golden.MatchPackets($"Packets/CorrectNpcHeights/World-Request-{name}", FakeWorld.Drain(player),
                "CorrectNpcHeights 0x114 fed through the receive path: nothing is sent back (CorrectNpcHeightsGoldenTests).");
        }
    }
}
