// TeleporterTypedTests.cs: the teleporter entries of Game/Fixtures/Props.Movers (lane L3; lane L11's Travel calls them)
// for every kind of body, against the goldens the byte entries they replaced recorded (Golden/Packets/Prop/
// World-TeleportEffect-*, World-ManagedTeleport-*; the byte entries went in wave D3).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="Props.TeleportEffect(Player, TeleportPlayEffectRequest)"/> and
    /// <see cref="Props.ManagedTeleport(Player, TeleportManagedRequest)"/>: for each body (short, a refused effect, a full
    /// one, a longer one; a short hop, a pad with no pair) what the traveller and a player beside them are sent and the
    /// lines logged are the golden's, recorded while the byte forms still sat beside them and did the same.
    /// </summary>
    public sealed class TeleporterTypedTests
    {
        private const ulong Me = 0x7DA0_0001, Watcher = 0x7DA0_0002;

        private static byte[] Effect(ulong first, uint effect, uint duration, int extra = 0)
            => new Layout().U64(first).U32(effect).U32(duration).Raw(Enumerable.Repeat((byte)7, extra).ToArray()).ToArray();

        public static IEnumerable<object[]> EffectBodies
            => new (string Name, byte[] Body)[]
            {
                ("Empty", new byte[0]), ("Short", Effect(0x55, 1234, 2500)[..15]), ("NoEffect", Effect(0x55, 0, 2500)),
                ("EffectTooHigh", Effect(0x55, 1_000_001, 2500)), ("Full", Effect(0x55, 1234, 2500)),
                ("LongDuration", Effect(0x55, 1234, 20_000)), ("Trailing", Effect(0x55, 1234, 2500, extra: 5)),
            }.Select(c => new object[] { c.Name, c.Body });

        public static IEnumerable<object[]> ManagedBodies
            => new (string Name, byte[] Body)[]
            {
                ("Empty", new byte[0]), ("Short", new byte[7]), ("GuidOnly", BitConverter.GetBytes(0x7DAF_0001ul)),
                ("Full", new Layout().U64(0x7DAF_0001).U8(0).U32(1).U32(0).U32(uint.MaxValue).U64(0).U64(0).ToArray()),
            }.Select(c => new object[] { c.Name, c.Body });

        /// <summary>The packets both players are sent and the Props log lines while <paramref name="action"/> runs.</summary>
        private static (List<string> Packets, List<string> Lines) Run(WorldSession me, WorldSession watcher, Action action)
        {
            FakeWorld.Drain(me);
            FakeWorld.Drain(watcher);
            List<string> lines = LogLines.During(typeof(Props).FullName, action);
            // As hex, so the packets compare by their bytes.
            var packets = new List<string>();
            packets.AddRange(FakeWorld.Drain(me).Select(Convert.ToHexString));
            packets.AddRange(FakeWorld.Drain(watcher).Select(Convert.ToHexString));
            return (packets, lines);
        }

        /// <summary>One case's output as golden text: the packets (traveller's first, then the watcher's) and the log lines.</summary>
        private static string Text((List<string> Packets, List<string> Lines) run)
            => string.Join("\n", run.Packets.Select(p => "packet " + p).Concat(run.Lines.Select(l => "log " + l)));

        [Theory]
        [MemberData(nameof(EffectBodies))]
        public void TeleportEffect_MatchesTheGolden(string name, byte[] body)
        {
            using var scene = new TickScene();
            WorldSession me = scene.AddPlayer(Me, "Traveller", TickScene.GroundCentre);
            WorldSession watcher = scene.AddPlayer(Watcher, "Watcher", TickScene.GroundCentre + new Vector3(3f, 0f, 0f));
            Assert.True(ZoneMessage.TryRead(body, out TeleportPlayEffectRequest m));
            var typed = Run(me, watcher, () => Props.TeleportEffect(me.Player, m));
            Golden.MatchText($"Packets/Prop/World-TeleportEffect-{name}", Text(typed),
                $"Props.TeleportEffect, body {name}: what the traveller and a player 3 m off are sent, and the Props log lines (TeleporterTypedTests).");
            Assert.Equal(body.Length >= 16 && body[8..12].Any(b => b != 0) && BitConverter.ToUInt32(body, 8) <= 1_000_000,
                typed.Packets.Count > 0);
        }

        [Theory]
        [MemberData(nameof(ManagedBodies))]
        public void ManagedTeleport_MatchesTheGolden(string name, byte[] body)
        {
            using var scene = new TickScene();
            WorldSession me = scene.AddPlayer(Me, "Traveller", TickScene.GroundCentre);
            WorldSession watcher = scene.AddPlayer(Watcher, "Watcher", TickScene.GroundCentre + new Vector3(3f, 0f, 0f));
            Assert.True(ZoneMessage.TryRead(body, out TeleportManagedRequest m));
            var typed = Run(me, watcher, () => Props.ManagedTeleport(me.Player, m));
            Golden.MatchText($"Packets/Prop/World-ManagedTeleport-{name}", Text(typed),
                $"Props.ManagedTeleport, body {name}: what the traveller and a player 3 m off are sent, and the Props log lines (TeleporterTypedTests).");
            Assert.Equal(body.Length >= 8 ? 1 : 0, typed.Lines.Count);   // "refused (no pad pair here)"
        }
    }
}
