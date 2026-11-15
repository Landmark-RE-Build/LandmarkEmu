// PaletteGoldenTests.cs: the send-site and request goldens of PaletteBase 0xF5 (u16 sub), recorded on the code before
// the family got its models (Phase 4 lane L7, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// PaletteBase 0xF5 (u16 sub) of Game/Construction/Palettes, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Palette/World-Update.hex</c>: PaletteUpdate (5) {str name, u64 id, u32 n × entry, bool,
    ///     u32} of a character with no saved slot (the empty character database; a saved slot needs a database row, so the
    ///     entry layout is pinned by <c>PacketLayoutTests.L7.PaletteUpdate_WritesEachSlotAsTheServerDid</c>);</item>
    ///   <item><c>World-Requests.txt</c>: what the sender is sent for client packets fed through the receive path: AddEntry
    ///     (3) and DeleteEntry (4) for another palette, both too short, SlotUpdates (7), Create (1) and an unknown sub. An
    ///     edit of the player's own palette saves in the background and answers from there, so it is not recorded.</item>
    /// </list>
    /// </summary>
    public sealed class PaletteGoldenTests
    {
        private const ulong Builder = 0x7D71_0001;
        private const ulong OtherPalette = 0x1234_5678;

        private static byte[] Wire(ushort sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.PaletteBase, BitConverter.GetBytes(sub).Concat(body).ToArray());

        private static byte[] AddEntry(ulong palette)
            => BitConverter.GetBytes(palette).Concat(BitConverter.GetBytes(3u)).Concat(BitConverter.GetBytes(2u))
                .Concat(BitConverter.GetBytes(0x55ul)).ToArray();

        private static byte[] DeleteEntry(ulong palette)
            => BitConverter.GetBytes(palette).Concat(BitConverter.GetBytes(3u)).ToArray();

        [Fact]
        public void World_Update_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession builder = world.Session(Builder, "Builder");
            FakeWorld.Drain(builder);
            Palettes.Send(builder.Player);
            Golden.MatchPackets("Packets/Palette/World-Update", FakeWorld.Drain(builder),
                "PaletteBase 0xF5 sub 5 PaletteUpdate of a character without saved slots (PaletteGoldenTests).");
        }

        [Fact]
        public void World_Requests_MatchTheGolden()
        {
            var cases = new (string Name, ushort Sub, byte[] Body)[]
            {
                ("AddEntryOtherPalette", 3, AddEntry(OtherPalette)),
                ("AddEntryTrailing", 3, AddEntry(OtherPalette).Concat(new byte[] { 7, 7 }).ToArray()),
                ("AddEntryShort", 3, AddEntry(OtherPalette).Take(23).ToArray()),
                ("DeleteEntryOtherPalette", 4, DeleteEntry(OtherPalette)),
                ("DeleteEntryShort", 4, DeleteEntry(OtherPalette).Take(11).ToArray()),
                ("SlotUpdates", 7, BitConverter.GetBytes(1u).Concat(BitConverter.GetBytes(OtherPalette)).ToArray()),
                ("Create", 1, Array.Empty<byte>()),
                ("UnknownSub", 9, new byte[] { 1, 2, 3 }),
            };
            var text = new StringBuilder();
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession builder = world.Session(Builder, "Builder");
            FakeWorld.Drain(builder);
            foreach ((string name, ushort sub, byte[] body) in cases)
            {
                FakeWorld.FeedUnchecked(builder, Wire(sub, body));
                List<byte[]> sent = FakeWorld.Drain(builder);
                text.Append($"{name}: {sent.Count} packet(s)\n");
                foreach (byte[] packet in sent)
                    text.Append($"  {Convert.ToHexString(packet)}\n");
            }
            Golden.MatchText("Packets/Palette/World-Requests", text.ToString(),
                "What the sender is sent for each PaletteBase 0xF5 request case (PaletteGoldenTests).");
        }
    }
}
