// HeroicMovementGoldenTests.cs: the request and relay goldens of the HeroicMovement family (0x105, u8 sub, both
// directions), recorded on the code before the family got its models (rewrite Phase 4 lane L9, commit A of the
// per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/HeroicMovement/World-Request-&lt;case&gt;.hex</c>: what a viewer in range (then the sender) is
    /// sent for each HeroicMovement packet {u8 sub, u64 own guid, body} the sender's client sends, fed through the
    /// receive path (<see cref="HeroicMovement"/>): FireGrapplingHook (1) and TerminateGrappleHookEffects (4) relayed as
    /// they came; SetHeroicMovement (2 {bool}) on, off, and without its bool; SwimmingUpdate (3 {u8 flags, f32 depth,
    /// [f32, f32]}) quantised, with the 0x40 heights, too short; the grapple pull (5, not relayed), an unhandled sub, a
    /// packet without its guid and an empty body; and the catch-up of a viewer who walks into range of a swimmer.
    /// </summary>
    public sealed class HeroicMovementGoldenTests
    {
        private const uint Zone = 0x7D9105;   // a landscape no other test uses
        private const ulong Mover = 0x7D90_0301;
        private const ulong Viewer = 0x7D90_0302;

        private static byte[] Packet(byte sub, ulong entity, params byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.HeroicMovement, new[] { sub }.Concat(BitConverter.GetBytes(entity)).Concat(body).ToArray());

        private static byte[] Swim(byte flags, params float[] values)
            => new[] { flags }.Concat(values.SelectMany(BitConverter.GetBytes)).ToArray();

        public static IEnumerable<object[]> Requests => new[]
        {
            "Grapple", "Terminate", "HeroicOn", "HeroicOff", "HeroicEmpty", "Swim", "SwimHeights", "SwimShort", "Pull",
            "Unknown", "NoGuid", "Empty", "CatchUp",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession At(ulong guid, float x)
            {
                WorldSession s = world.Session(guid, "Hero" + (guid & 0xFF));
                s.CharacterForTests.PositionX = x;
                s.CharacterForTests.ZoneId = Zone;
                s.Player.LoadingScreenDown = true;
                PlayerManager.PlayersForTests.Add(s.Player);
                return s;
            }
            WorldSession mover = At(Mover, 0f), viewer = At(Viewer, name == "CatchUp" ? 900f : 50f);
            try
            {
                void Feed(byte[] wire) => FakeWorld.Feed(mover, wire);
                void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(mover, wire);
                switch (name)
                {
                    case "Grapple": Feed(Packet(1, Mover, Enumerable.Range(1, 41).Select(i => (byte)i).ToArray())); break;
                    case "Terminate":
                        Feed(Packet(1, Mover, new byte[41]));
                        Feed(Packet(4, Mover, 7, 7));
                        break;
                    case "HeroicOn": Feed(Packet(2, Mover, 1)); break;
                    case "HeroicOff":
                        Feed(Packet(2, Mover, 5));
                        Feed(Packet(2, Mover, 0));
                        break;
                    case "HeroicEmpty": Feed(Packet(2, Mover)); break;
                    case "Swim": Feed(Packet(3, Mover, Swim(0, 0.51f))); break;
                    case "SwimHeights": Feed(Packet(3, Mover, Swim(0x40, -2.3f, 10.02f, -0.01f))); break;
                    case "SwimShort": Feed(Packet(3, Mover, 1, 2, 3)); break;
                    case "Pull": Feed(Packet(5, Mover, 1, 2)); break;
                    case "Unknown": Unchecked(Packet(6, Mover, 1, 2)); break;
                    case "NoGuid": Unchecked(ZoneWire.Of(ZoneMessageOpcode.HeroicMovement, new byte[] { 2, 1, 2, 3 })); break;
                    case "Empty": Unchecked(ZoneWire.Of(ZoneMessageOpcode.HeroicMovement, Array.Empty<byte>())); break;
                    case "CatchUp":
                        Feed(Packet(3, Mover, Swim(0x40, -1f, 3f, 4f)));
                        viewer.LastPositionForTests = new System.Numerics.Vector3(20f, 0f, 0f);
                        HeroicMovement.CatchUp(mover.Player);
                        break;
                }
                Golden.MatchPackets($"Packets/HeroicMovement/World-Request-{name}",
                    FakeWorld.Drain(viewer).Concat(FakeWorld.Drain(mover)).ToList(),
                    "HeroicMovement 0x105 from the mover's client, then what a viewer (then the mover) is sent (HeroicMovementGoldenTests).");
            }
            finally
            {
                foreach (WorldSession s in new[] { mover, viewer })
                {
                    PlayerManager.PlayersForTests.Remove(s.Player);
                    HeroicMovement.Forget(s.Player);
                }
            }
        }
    }
}
