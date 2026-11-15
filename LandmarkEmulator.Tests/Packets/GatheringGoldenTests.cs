// GatheringGoldenTests.cs: the send-site goldens of Game/Production/Gathering's harvest failure (Ability 0x27 sub 0xD
// EffectEnd, a family lane L9 owns), recorded on the code before the site moved onto L9's model (rewrite Phase 5 wave
// D1, lane L5; commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// What a player is sent, as whole wire packets, for a failed harvest (<see cref="Gathering.HarvestFail"/>), in
    /// <c>Golden/Packets/Gathering/L5-HarvestFail-&lt;case&gt;.hex</c>: Ability EffectEnd (wire 27 00 0D 00, the ability
    /// header, then the player as key, +0x38 and target, fraction 0 and the reason), one case per kind of body:
    /// <list type="bullet">
    ///   <item><c>Prevent</c>: reason 3 (not possible), no resource;</item>
    ///   <item><c>Tier</c>: reason 2 (tool rating too low);</item>
    ///   <item><c>Pulverizer</c>: reason 7 with a resource (the u32 the client shows for a pulverizer-only resource);</item>
    ///   <item><c>ReasonOne</c>: reason 1, the short body (the client reads the resource and the last u32 only for
    ///     another reason, so neither is written).</item>
    /// </list>
    /// </summary>
    public sealed class GatheringGoldenTests
    {
        private const ulong Me = 0x7A27_0D01;

        public static IEnumerable<object[]> Cases => new[]
        {
            new object[] { "Prevent", Gathering.HarvestPrevent, 0u },
            new object[] { "Tier", Gathering.HarvestTier, 0u },
            new object[] { "Pulverizer", Gathering.HarvestPulverizer, 0x0001_2345u },
            new object[] { "ReasonOne", 1u, 0x0001_2345u },
        };

        [Theory]
        [MemberData(nameof(Cases))]
        public void HarvestFail_MatchesTheGolden(string name, uint reason, uint resource)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Me, "Harvester");
            FakeWorld.Drain(player);
            Gathering.HarvestFail(player.Player, reason, resource);
            Golden.MatchPackets($"Packets/Gathering/L5-HarvestFail-{name}", FakeWorld.Drain(player),
                "Ability 0x27 EffectEnd 0xD for a failed harvest (Gathering.HarvestFail), one reason (GatheringGoldenTests).");
        }
    }
}
