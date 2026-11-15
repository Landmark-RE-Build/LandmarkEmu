// GriefGoldenTests.cs: the send-site goldens of the Grief family (GriefBase 0xC0, u8 sub, server to client), recorded
// on the code before the family got its models (rewrite Phase 4 lane L9, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Grief/World-&lt;case&gt;.hex</c>: what the player is sent by the grief system's entry points
    /// (<see cref="Grief"/>): SetPoints (sub 1 {i32 points, i32 damage points}) as Show sends it (both -1) and as an admin
    /// sets them; SetLevel (2 {i32 old, i32 new}) up to the equipment lock (with its chat line) and back; Reset (3 {}).
    /// The character database is the empty stand-in (<see cref="PlayerGoldenDatabase"/>).
    /// </summary>
    public sealed class GriefGoldenTests
    {
        private const ulong Guid = 0x7D90_0401;

        public static IEnumerable<object[]> Cases => new[]
        {
            "Show", "SetPoints", "SetLevel", "SetLevelBack", "Reset",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Griefer");
            switch (name)
            {
                case "Show": Grief.Show(player.Player); break;
                case "SetPoints": Grief.SetPoints(player.Player, 12, -1); break;
                case "SetLevel": Grief.SetLevel(player.Player, Grief.EquipmentLockLevel); break;
                case "SetLevelBack":
                    Grief.SetLevel(player.Player, Grief.EquipmentLockLevel);
                    Grief.SetLevel(player.Player, 1);
                    break;
                case "Reset":
                    Grief.SetLevel(player.Player, Grief.EquipmentLockLevel);
                    Grief.Reset(player.Player);
                    break;
            }
            Golden.MatchPackets($"Packets/Grief/World-{name}", FakeWorld.Drain(player),
                "GriefBase 0xC0 from the grief system's entry points: show, set points, set level, reset (GriefGoldenTests).");
        }
    }
}
