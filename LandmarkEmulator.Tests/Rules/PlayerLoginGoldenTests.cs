using static LandmarkEmulator.Tests.Support.PlayerGoldenWorld;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Goldens of a login, packet by packet (docs/refactor-plan.md: the player rework moves the login sequence out of
    /// <see cref="WorldSession"/> into the player and a world-entry class; these files prove the move sent the same
    /// bytes in the same order).
    ///
    /// <para><b>What is recorded.</b> <see cref="LoginBurst_NewcomerAndObserver"/>: the fixture character Alpha logs in
    /// next to Bravo, who is already in the world a few metres away. The steps are the ones its client drives, and
    /// each step's golden holds every whole wire packet the server sent in answer (taken from the link after a flush,
    /// as the client receives them), for Alpha and, in a second file, for Bravo:</para>
    /// <list type="number">
    ///   <item><c>1-ZoneConnect</c>: the gateway attaches the connection with the character loaded
    ///     (<see cref="WorldSession.OnCharacterLogin"/>): zone details, initialisation, game settings, reference data,
    ///     skill base, the item definitions list, SendSelf;</item>
    ///   <item><c>2-ClientIsReady</c>: the first ClientIsReady: tints, palette, stats, caster info, loadouts, zone data,
    ///     terrain manifest, preferences, prop list ... (ZoneIn.ClientIsReady);</item>
    ///   <item><c>3-ClientFinishedLoading</c>: the build-mode HUD reset (ZoneIn.ClientFinishedLoading);</item>
    ///   <item><c>4-FirstMovement</c>: the first full movement update: the player enters the world
    ///     (<see cref="PlayerManager.Enter"/>: health, currencies, resources, designs, claims, friends, guild, store,
    ///     MOTD ...), still held behind its loading screen, so Bravo is not told yet;</item>
    ///   <item><c>5-LoadingScreenDown</c>: ClientLoading {0}: the two are introduced to each other
    ///     (AddLightweightPc and equipment, both ways);</item>
    ///   <item><c>6-FirstSteps</c>: two walking updates and a turn: Alpha's movement reaches Bravo (PlayerUpdatePosition,
    ///     in the remote frame);</item>
    ///   <item><c>7-FullCharacterRequests</c>: each client asks for the other's full character and gets
    ///     LightweightToFullPc.</item>
    /// </list>
    /// <para><see cref="SendSelf_OfEachFixture"/>: the SendSelf packet alone for every fixture (Alpha, Bravo, Charlie:
    /// different race, gender, profile, look, items, coins, saved spot, membership and admin flag).</para>
    ///
    /// <para><b>Determinism.</b> Everything runs in a <see cref="PlayerGoldenWorld"/> (manual clock, seeded random
    /// numbers, reset statics, an empty database, fixture tables); each scenario runs twice and must give the same bytes
    /// before it is compared with its golden. SendSelf's creation date is a local time; under the manual clock
    /// it is sent as UTC, the same on every machine (<see cref="ExpectCreationDate"/> checks it is there).</para>
    ///
    /// <para><b>Re-recording.</b> Only for a deliberate layout change, in a tests-only commit:
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=PlayerLoginGolden tools/refactor/buildq.sh test</c> (Golden/README.md). The
    /// <c>2-ClientIsReady</c> file is large (about 2.7 MB of hex): it carries the 735 KB tint definition table.</para>
    /// </summary>
    public sealed class PlayerLoginGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        private const string Area = "Player/LoginBurst";

        /// <summary>Alpha's own position for its first movement updates: a few metres from Bravo's saved spot.</summary>
        private static readonly Vector3 AlphaSpawn = new(10f, 20f, -5f);

        private sealed record Step(string Name, List<byte[]> Newcomer, List<byte[]> Observer);

        /// <summary>The login burst (see the class summary); returns each step's packets for both players.</summary>
        private static List<Step> LoginBurst()
        {
            var steps = new List<Step>();
            using var world = new PlayerGoldenWorld();
            WorldSession bravo = world.InWorld(Bravo);
            WorldSession alpha = world.Connect(Alpha);

            void Run(string name, Action action)
            {
                action();
                steps.Add(new Step(name, FakeWorld.Drain(alpha), FakeWorld.Drain(bravo)));
            }

            Run("1-ZoneConnect", () => alpha.OnCharacterLogin(Character(Alpha)));
            Run("2-ClientIsReady", () => FakeWorld.Feed(alpha, ZoneWire.Of<ClientIsReady>(Array.Empty<byte>())));
            Run("3-ClientFinishedLoading", () => FakeWorld.Feed(alpha, ZoneWire.Of<ClientFinishedLoading>(Array.Empty<byte>())));
            Run("4-FirstMovement", () => FakeWorld.Feed(alpha,
                PlayerGoldenFrames.Full(AlphaSpawn, Quaternion.Identity, Vector3.Zero, PlayerGoldenFrames.OnGround, sequence: 1),
                Channel.PositionUpdate));
            Run("5-LoadingScreenDown", () => FakeWorld.Feed(alpha, ZoneWire.Of<PlayerUpdateLoading>(new byte[] { 0 })));
            Run("6-FirstSteps", () =>
            {
                FakeWorld.Feed(alpha, PlayerGoldenFrames.Move(AlphaSpawn + new Vector3(0.5f, 0f, 0f), new Vector3(2f, 0f, 0f), sequence: 2),
                    Channel.PositionUpdate);
                FakeWorld.Feed(alpha, PlayerGoldenFrames.Move(AlphaSpawn + new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f), sequence: 3),
                    Channel.PositionUpdate);
                FakeWorld.Feed(alpha, PlayerGoldenFrames.Turn(Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.5f), sequence: 4),
                    Channel.PositionUpdate);
            });
            // Each client asks for the other's full character (FullCharacterDataRequest 0x26/0x5E {u64 guid}), as it does
            // for every lightweight character it is shown: answered with LightweightToFullPc.
            Run("7-FullCharacterRequests", () =>
            {
                FakeWorld.Feed(bravo, ZoneWire.Of<PlayerUpdateFullCharacterDataRequest>(w => w.Write(alpha.Player.PlayerGuid)));
                FakeWorld.Feed(alpha, ZoneWire.Of<PlayerUpdateFullCharacterDataRequest>(w => w.Write(bravo.Player.PlayerGuid)));
            });
            return steps;
        }

        [Fact]
        public void LoginBurst_NewcomerAndObserver()
        {
            List<Step> first = LoginBurst();
            List<Step> second = LoginBurst();
            PlayerGoldenAssert.SameSteps(first.Select(s => (s.Name, s.Newcomer, s.Observer)).ToList(),
                second.Select(s => (s.Name, s.Newcomer, s.Observer)).ToList());

            // Not an empty recording: the login sent SendSelf, Enter ran, and the two met.
            Assert.Contains(first[0].Newcomer, p => PlayerGoldenAssert.OpcodeOf(p) == ZoneMessageOpcode.SendSelfToClient);
            Assert.Contains(first[3].Newcomer, p => PlayerGoldenAssert.OpcodeOf(p) == ZoneMessageOpcode.MOTD);
            Assert.Contains(first[4].Observer, p => PlayerGoldenAssert.OpcodeOf(p) == ZoneMessageOpcode.PlayerUpdateAddLightweightPcWire);
            Assert.Contains(first[4].Newcomer, p => PlayerGoldenAssert.OpcodeOf(p) == ZoneMessageOpcode.PlayerUpdateAddLightweightPcWire);
            Assert.Contains(first[5].Observer, p => PlayerGoldenAssert.OpcodeOf(p) == ZoneMessageOpcode.PlayerUpdatePosition);
            Assert.Empty(first[3].Observer);   // held behind the newcomer's loading screen

            foreach (Step step in first)
            {
                List<byte[]> newcomer = step.Name == "1-ZoneConnect" ? ExpectCreationDate(step.Newcomer, Alpha) : step.Newcomer;
                Golden.MatchPackets($"{Area}/Newcomer-Alpha/{step.Name}", newcomer,
                    $"Login burst, step {step.Name}: what the newcomer Alpha was sent (Rules/PlayerLoginGoldenTests.cs).");
                Golden.MatchPackets($"{Area}/Observer-Bravo/{step.Name}", step.Observer,
                    $"Login burst, step {step.Name}: what Bravo, in the world nearby, was sent (Rules/PlayerLoginGoldenTests.cs).");
            }
        }

        /// <summary>Each fixture's SendSelf packet, from its login (OnCharacterLogin), and its order in the zone-connect burst.</summary>
        private static Dictionary<string, (List<byte[]> SendSelf, string Order)> SendSelves()
        {
            var result = new Dictionary<string, (List<byte[]>, string)>();
            foreach (Fixture f in Fixtures)
            {
                using var world = new PlayerGoldenWorld();
                WorldSession session = world.Connect(f);
                session.OnCharacterLogin(Character(f));
                List<byte[]> burst = FakeWorld.Drain(session);
                List<byte[]> self = burst.Where(p => PlayerGoldenAssert.OpcodeOf(p) == ZoneMessageOpcode.SendSelfToClient).ToList();
                string order = string.Join("\n", burst.Select(p => $"{PlayerGoldenAssert.OpcodeOf(p)} {p.Length}"));
                result[f.Name] = (ExpectCreationDate(self, f), order);
            }
            return result;
        }

        [Fact]
        public void SendSelf_OfEachFixture()
        {
            var first = SendSelves();
            var second = SendSelves();
            foreach (Fixture f in Fixtures)
            {
                PlayerGoldenAssert.SamePackets($"SendSelf {f.Name}", first[f.Name].SendSelf, second[f.Name].SendSelf);
                Assert.Single(first[f.Name].SendSelf);
                Golden.MatchPackets($"Player/SendSelf/{f.Name}", first[f.Name].SendSelf,
                    $"SendSelfToClient of the fixture {f.Name} at its login (Rules/PlayerLoginGoldenTests.cs; creation date normalised to UTC).");
                // The zone-connect burst's packet order and sizes per fixture (the bytes of Alpha's are in the login burst).
                Golden.MatchText($"Player/SendSelf/{f.Name}-ZoneConnectOrder", first[f.Name].Order,
                    $"Packets of {f.Name}'s zone connect (OnCharacterLogin), in order: opcode, wire length.");
            }
        }
    }
}
