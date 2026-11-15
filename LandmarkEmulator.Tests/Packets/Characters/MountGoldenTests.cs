// MountGoldenTests.cs: the request goldens of MountBase 0xA1 (u8 sub, C→S; Landmark has no mounts), recorded on the code
// before the family moved onto its models (rewrite Phase 4 lane L10, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// MountBase 0xA1 fed through the receive path (Network/Handlers/Characters/MountHandler): the server only logs a
    /// debug line, so each <c>Golden/Packets/Mount/World-Request-&lt;case&gt;.hex</c> pins that nothing is sent back.
    /// Cases: DismountRequest (sub 3) with flag 0 and flag 1 (the 0.695 client's two senders), an empty and an over-long
    /// one, and the other client subs (MountRequest 1, MountSpawn 6, MountSpawnByItemDefinitionId 8, SeatChangeRequest
    /// 0xA, SeatSwapResponse 0xD).
    /// </summary>
    public sealed class MountGoldenTests
    {
        public static IEnumerable<object[]> Requests => new (string Name, string Hex)[]
        {
            ("Dismount0", "A1000300"), ("Dismount1", "A1000301"), ("DismountEmpty", "A10003"), ("DismountTrailing", "A1000301EEEEEEEE"),
            ("Mount", "A10001"), ("Spawn", "A1000601000000"), ("SpawnByItem", "A100080100000002000000"),
            ("SeatChange", "A1000A01"), ("SeatSwap", "A1000D01"),
        }.Select(c => new object[] { c.Name, c.Hex });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name, string hex)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(0x7D80_0301, "Rider");
            FakeWorld.FeedUnchecked(player, Convert.FromHexString(hex));
            Golden.MatchPackets($"Packets/Mount/World-Request-{name}", FakeWorld.Drain(player),
                "MountBase 0xA1 fed through the receive path: nothing is sent back (MountGoldenTests).");
        }
    }
}
