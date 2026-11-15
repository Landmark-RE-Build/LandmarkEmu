// ProjectileGoldenTests.cs: the send-site goldens of the Projectile family (ProjectileBase 0xEE, i16 sub, server to
// client only), recorded on the code before the family got its models (rewrite Phase 5 wave D1 lane L9, commit A of the
// per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Projectile/World-&lt;case&gt;.hex</c>: what the viewers are sent by <see cref="Projectiles"/>:
    /// Create (sub 1) with the definition's speed and the aim point's distance as the range, with a speed and a range of
    /// its own, with no direction (straight up); Delete (sub 3) for a hit and a miss; and both to a viewer still waiting
    /// for its re-zone (nothing is sent to it). Two viewers see every shot, so the packet is pinned once per receiver.
    /// </summary>
    public sealed class ProjectileGoldenTests
    {
        private const ulong Guid = 0x7D90_0601;
        private const ulong Viewer = 0x7D90_0602;

        public static IEnumerable<object[]> Cases => new[]
        {
            "Create", "CreateSpeedRange", "CreateNoDirection", "DeleteHit", "DeleteMiss", "Rezoning",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession shooter = world.Session(Guid, "Shooter");
            WorldSession viewer = world.Session(Viewer, "Watcher");
            Player[] viewers = { shooter.Player, viewer.Player };
            var origin = new Vector3(1.5f, 2.5f, -3.5f);
            var aim = new Vector3(11.5f, 2.5f, -3.5f);
            switch (name)
            {
                case "Create":
                    Projectiles.Create(viewers, 7, 1234, origin, new Vector3(2f, 0f, 0f), Guid, aim, 0x5150);
                    break;
                case "CreateSpeedRange":
                    Projectiles.Create(viewers, 8, 1235, origin, new Vector3(0f, 3f, 4f), Guid, aim, 0, speed: 12.5f, range: 40f);
                    break;
                case "CreateNoDirection":
                    Projectiles.Create(viewers, 9, 1236, origin, Vector3.Zero, 0, origin, 0);
                    break;
                case "DeleteHit":
                    Projectiles.Delete(viewers, 7, aim, true, 0x5150);
                    break;
                case "DeleteMiss":
                    Projectiles.Delete(viewers, 8, origin, false, 0);
                    break;
                case "Rezoning":
                    viewer.Player.RezoneTarget = new Vector3(100f, 0f, 100f);
                    Projectiles.Create(viewers, 10, 1234, origin, Vector3.UnitX, Guid, aim, 0);
                    Projectiles.Delete(viewers, 10, aim, false, 0);
                    break;
            }
            Golden.MatchPackets($"Packets/Projectile/World-{name}", FakeWorld.Drain(shooter).Concat(FakeWorld.Drain(viewer)).ToList(),
                "ProjectileBase 0xEE from Projectiles: Create 1 and Delete 3, the shooter's packets then the viewer's (ProjectileGoldenTests).");
        }
    }
}
