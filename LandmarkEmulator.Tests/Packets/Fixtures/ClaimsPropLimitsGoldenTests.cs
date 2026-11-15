// ClaimsPropLimitsGoldenTests.cs: the send-site golden of Claims 0xF9 sub 0x61 UpdatePropLimits, the one Claims sub the
// Fixtures lane owns, recorded on the code before it got its model (Phase 4 lane L3, commit A of the per-family recipe,
// docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Claims/L3-UpdatePropLimits.hex</c>: Game/Fixtures/PropLimits' private Send, the site's prop
    /// category counts {u64 site, u32 n, n × (u32 category name, u32 count, u32 max)} (chests, creature spawners) of two
    /// sites with nothing on them (the counts 0, the caps the server's).
    /// </summary>
    public sealed class ClaimsPropLimitsGoldenTests
    {
        private const ulong Viewer = 0x7DA0_0001;

        [Fact]
        public void UpdatePropLimits_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession viewer = world.Session(Viewer, "Viewer");
            Private.Call(typeof(PropLimits), "Send", viewer, 0x7DA5_0001ul);
            Private.Call(typeof(PropLimits), "Send", viewer, ulong.MaxValue);
            Golden.MatchPackets("Packets/Claims/L3-UpdatePropLimits", FakeWorld.Drain(viewer),
                "Claims 0xF9 sub 0x61 UpdatePropLimits of two sites (ClaimsPropLimitsGoldenTests).");
        }
    }
}
