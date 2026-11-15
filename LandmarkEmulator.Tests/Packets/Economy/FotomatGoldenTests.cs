// FotomatGoldenTests.cs: the request and send-site goldens of the Fotomat family (FotomatBase 0x98, i16 sub, both
// directions), recorded on the code before the family got its models (rewrite Phase 4 lane L8, commit A of the
// per-family recipe, docs/packets/recipe.md).

using CommercePackets = LandmarkEmulator.CommerceServer.ClientPackets;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Fotomat/</c>, three groups:
    /// <list type="bullet">
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the player is sent for each Fotomat request fed through the
    ///     receive path with the in-process commerce back end (<see cref="Portraits.Handle(Player, FotomatPortraitDataRequest)"/>): PortraitDataRequest 2 for
    ///     a stored portrait, a kind with no image, another kind, no kind, a short character; GeneratePortraitRequest 1,
    ///     PlayerImageData 3 from the client, an unhandled sub, one byte and an empty body.</item>
    ///   <item><c>World-Send.hex</c>: the world's send sites called directly: <see cref="Portraits.Send"/> and the
    ///     in-process seam's <see cref="LocalCommerceService.PortraitSend"/> for a stored image, and what the commerce
    ///     client sends while the service is unreachable (<see cref="RemoteCommerceService"/>: nothing).</item>
    ///   <item><c>Commerce-Builders.hex</c>: the Fotomat packet the commerce service's <see cref="CommercePackets"/>
    ///     builds (PlayerImageData), whole packets.</item>
    /// </list>
    /// The stored images are written to the server's Portraits folder under a character id no other test uses and are
    /// deleted afterwards.
    /// </summary>
    public sealed class FotomatGoldenTests
    {
        private const ulong Guid = 0x7D80_0501;
        private const ulong Pictured = 0x7D80_05F1;
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 };

        private static string PortraitFile(string kind)
            => Path.Combine(AppContext.BaseDirectory, "Portraits", $"{Pictured}_{kind.ToLowerInvariant()}.png");

        private static byte[] Packet(short sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.FotomatBase, BitConverter.GetBytes(sub).Concat(body).ToArray());

        private static byte[] DataRequest(ulong character, string kind)
            => Packet(Portraits.DataRequestSub, Wire.Write(w => { w.Write(character); if (kind != null) w.Write(kind); }));

        public static IEnumerable<object[]> Requests => new[]
        {
            "Portrait", "HeadshotMissing", "OtherKind", "NoKind", "ShortCharacter", "Generate", "ImageData", "Unknown",
            "OneByte", "Empty",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Painter");
            try
            {
                Portraits.Store(Pictured, "Portrait", Png);
                byte[] wire = name switch
                {
                    "Portrait" => DataRequest(Pictured, "Portrait"),
                    "HeadshotMissing" => DataRequest(Pictured, "Headshot"),
                    "OtherKind" => DataRequest(Pictured, "Avatar"),
                    "NoKind" => DataRequest(Pictured, null),
                    "ShortCharacter" => Packet(Portraits.DataRequestSub, new byte[] { 1, 2, 3, 4 }),
                    "Generate" => Packet(Portraits.GenerateSub, Enumerable.Range(0, 16).Select(i => (byte)i).ToArray()),
                    "ImageData" => Packet(Portraits.ImageDataSub, Wire.Write(w => { w.Write(Pictured); w.Write("Portrait"); })),
                    "Unknown" => Packet(9, new byte[] { 0, 0, 0, 0 }),
                    "OneByte" => ZoneWire.Of(ZoneMessageOpcode.FotomatBase, new byte[] { 2 }),
                    _ => ZoneWire.Of(ZoneMessageOpcode.FotomatBase, Array.Empty<byte>()),
                };
                FakeWorld.FeedUnchecked(player, wire);
                Golden.MatchPackets($"Packets/Fotomat/World-Request-{name}", FakeWorld.Drain(player),
                    "FotomatBase 0x98 fed through the receive path with the in-process commerce back end (FotomatGoldenTests).");
            }
            finally
            {
                File.Delete(PortraitFile("Portrait"));
            }
        }

        [Fact]
        public void World_Send_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Painter");
            var packets = new List<byte[]>();
            try
            {
                Assert.False(Portraits.Send(player.Player, Pictured, "Portrait"));
                Portraits.Store(Pictured, "Portrait", Png);
                Portraits.Store(Pictured, "Headshot", Png.Take(9).ToArray());
                Assert.True(Portraits.Send(player.Player, Pictured, "Portrait"));
                Assert.True(new LocalCommerceService().PortraitSend(player.Player, Pictured, "Headshot"));
                packets.AddRange(FakeWorld.Drain(player));
                var remote = new RemoteCommerceService("127.0.0.1:1", 1);
                // The requests as the dispatcher reads them (the body after the u8 sub: the i16 sub's high byte first).
                Assert.True(ZoneMessage.TryRead(new byte[] { 0 }.Concat(Wire.Write(w => { w.Write(Pictured); w.Write("Portrait"); })).ToArray(),
                    out FotomatPortraitDataRequest dataRequest));
                Assert.True(ZoneMessage.TryRead(new byte[] { 0 }, out FotomatGeneratePortraitRequest generate));
                remote.PortraitRequest(player.Player, dataRequest);
                remote.PortraitRequest(player.Player, generate);
                remote.PortraitSend(player.Player, Pictured, "Portrait");
                SweepRecorder.SettleBackgroundWork(player);
                packets.AddRange(FakeWorld.Drain(player));
            }
            finally
            {
                File.Delete(PortraitFile("Portrait"));
                File.Delete(PortraitFile("Headshot"));
            }
            Golden.MatchPackets("Packets/Fotomat/World-Send", packets,
                "FotomatBase 0x98 world send sites called directly, then the commerce client while the service is unreachable (FotomatGoldenTests).");
        }

        [Fact]
        public void Commerce_Builders_MatchTheGolden()
        {
            var packets = new List<byte[]>
            {
                CommercePackets.PlayerImageData(Pictured, "Portrait", Png),
                CommercePackets.PlayerImageData(5, "Headshot", Array.Empty<byte>()),
                CommercePackets.PlayerImageData(0, "", new byte[] { 0xFF }),
            };
            Golden.MatchPackets("Packets/Fotomat/Commerce-Builders", packets,
                "FotomatBase 0x98 packets the commerce service builds (CommerceServer ClientPackets), whole packets (FotomatGoldenTests).");
        }
    }
}
