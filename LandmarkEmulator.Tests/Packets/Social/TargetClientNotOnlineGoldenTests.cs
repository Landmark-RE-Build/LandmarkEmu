// TargetClientNotOnlineGoldenTests.cs: the send-site goldens of TargetClientNotOnline 0x1A (no sub, S→C), recorded on
// the code before the family got its new-form model (rewrite Phase 4 lane L1b, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="TargetNotOnline.Tell"/>: "[player] is not online" as the client's own 0x1A {u64 target, str name (31
    /// bytes at most)} when the setting <c>TargetNotOnlinePacket</c> is on, else as a system line (ShowSystemMessage
    /// 0x69). <c>Golden/Packets/TargetClientNotOnline/World-&lt;case&gt;.hex</c> records what the player was sent.
    /// </summary>
    public sealed class TargetClientNotOnlineGoldenTests
    {
        private const ulong Guid = 0x7D80_01A1, Target = 0x7D80_01A2;

        public static IEnumerable<object[]> Cases => new[] { "Packet", "PacketLongName", "PacketNoName", "Line" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_Tell_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            try
            {
                SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder().AddInMemoryCollection(
                    new Dictionary<string, string> { ["TargetNotOnlinePacket"] = name == "Line" ? "false" : "true" }).Build();
                WorldSession player = world.Session(Guid, "Asker");
                FakeWorld.Drain(player);
                bool told = TargetNotOnline.Tell(player.Player, Target, name switch
                {
                    "PacketLongName" => new string('n', 40),
                    "PacketNoName" => null,
                    _ => "Gone",
                });
                Golden.MatchPackets($"Packets/TargetClientNotOnline/World-{name}", FakeWorld.Drain(player),
                    $"TargetNotOnline.Tell (returned {told}): the packets the player was sent (TargetClientNotOnlineGoldenTests).");
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
            }
        }
    }
}
