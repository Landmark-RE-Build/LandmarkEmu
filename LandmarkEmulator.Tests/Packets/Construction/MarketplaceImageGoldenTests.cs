// MarketplaceImageGoldenTests.cs: the request goldens of MarketplaceImageBase 0x107 (u16 sub), recorded on the code
// before the family got its models (Phase 4 lane L7, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// MarketplaceImageBase 0x107 (u16 sub) of Game/Construction/Templates: the server only stores what the client
    /// uploads and sends nothing back. <c>Golden/Packets/MarketplaceImage/World-Requests.txt</c> records what the sender is
    /// sent for UploadRequest (1) {u64 design, u64 second, str folder, str size, u32, u32 index, u32 length + JPEG} cases
    /// fed through the receive path (a site shot for a site the player does not own, a design shot of the wrong size, a
    /// length above the cap, a short body, an empty body) and an unknown sub. A stored design shot needs a design row in
    /// the database, so it is not recorded.
    /// </summary>
    public sealed class MarketplaceImageGoldenTests
    {
        private const ulong Builder = 0x7D72_0001;

        private static byte[] Wire(ushort sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.MarketplaceImageBase, BitConverter.GetBytes(sub).Concat(body).ToArray());

        private static byte[] Upload(string folder, string size, uint index, uint length, byte[] jpeg)
            => global::LandmarkEmulator.Tests.Support.Wire.Write(w =>
            {
                w.Write(0x7D7A_0001ul);
                w.Write(0x7D7A_0002ul);
                w.Write(folder);
                w.Write(size);
                w.Write(0u);
                w.Write(index);
                w.Write(length);
                w.WriteBytes(jpeg);
            });

        [Fact]
        public void World_Requests_MatchTheGolden()
        {
            byte[] jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4 };
            byte[] site = Upload("", "small", 0, (uint)jpeg.Length, jpeg);
            var cases = new (string Name, ushort Sub, byte[] Body)[]
            {
                ("SiteShotNotOwned", 1, site),
                ("DesignShotWrongSize", 1, Upload("images/templates", "medium", 0, (uint)jpeg.Length, jpeg)),
                ("DesignShotOverCap", 1, Upload("images/templates", "small", 0, 600 * 1024, jpeg)),
                ("DesignShotMissingBytes", 1, Upload("images/templates", "small", 0, 64, jpeg)),
                ("Short", 1, site.Take(20).ToArray()),
                ("Empty", 1, Array.Empty<byte>()),
                ("UnknownSub", 2, site),
            };
            var text = new StringBuilder();
            using var world = new FakeWorld(deterministic: true);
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
            Golden.MatchText("Packets/MarketplaceImage/World-Requests", text.ToString(),
                "What the sender is sent for each MarketplaceImageBase 0x107 request case (MarketplaceImageGoldenTests).");
        }
    }
}
