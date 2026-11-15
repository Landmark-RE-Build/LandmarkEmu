// CommerceSmallFamiliesGoldenTests.cs: the send-site goldens of two commerce families without a sub,
// PlayerStudioRegistered 0xFE (S→C) and CommerceSessionResponse 0x78 (S→C, the answer to CommerceSessionRequest 0x77),
// recorded on the code before they got their new-form models (rewrite Phase 4 lane L8, commit A of the per-family
// recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/PlayerStudioRegistered/World-Send.hex</c>: PacketPlayerStudioRegistered 0xFE {u8 1}
    ///     as the world sends it at world entry, through the commerce seam in both modes
    ///     (<see cref="LocalCommerceService.SendPlayerStudioRegistered"/>).</item>
    ///   <item><c>Golden/Packets/CommerceSessionResponse/World-Request-&lt;case&gt;.hex</c>: what the player is sent for a
    ///     CommerceSessionRequest 0x77 fed through the receive path (the telemetry pre-dispatch stage answers
    ///     <c>{false, ""}</c>): an empty request, one with a body.</item>
    /// </list>
    /// </summary>
    public sealed class CommerceSmallFamiliesGoldenTests
    {
        private const ulong Guid = 0x7D80_0201;

        [Fact]
        public void World_PlayerStudioRegistered_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Creator");
            LocalCommerceService.SendPlayerStudioRegistered(player.Player);
            new LocalCommerceService().PlayerStudioRegistered(player.Player);
            Golden.MatchPackets("Packets/PlayerStudioRegistered/World-Send", FakeWorld.Drain(player),
                "PlayerStudioRegistered 0xFE from the world: the static send and the in-process seam (CommerceSmallFamiliesGoldenTests).");
        }

        public static IEnumerable<object[]> SessionRequests => new[] { "Empty", "Body" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(SessionRequests))]
        public void World_CommerceSessionRequest_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Creator");
            byte[] body = name == "Body" ? new byte[] { 1, 0, 0, 0, 0x41 } : Array.Empty<byte>();
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.CommerceSessionRequest, body));
            Golden.MatchPackets($"Packets/CommerceSessionResponse/World-Request-{name}", FakeWorld.Drain(player),
                "CommerceSessionRequest 0x77 fed through the receive path: the CommerceSessionResponse 0x78 answer (CommerceSmallFamiliesGoldenTests).");
        }
    }
}
