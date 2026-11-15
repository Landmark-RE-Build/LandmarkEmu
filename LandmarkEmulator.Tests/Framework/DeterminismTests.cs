namespace LandmarkEmulator.Tests.Framework
{
    /// <summary>
    /// Proves that a FakeWorld scene gives the same bytes every time (docs/refactor-plan.md, step 1a-det), which is what
    /// goldens rely on: two players log in, walk, chat and keep alive while the world ticks for a few seconds of
    /// manual-clock time, and everything both clients are sent (whole wire packets, in order, per tick) is recorded.
    ///
    /// <list type="bullet">
    ///   <item><see cref="TheSameScene_TwiceInARow_SendsTheSameBytes"/>: run it twice;</item>
    ///   <item><see cref="TheSameScene_AfterOtherWork_SendsTheSameBytes"/>: run it, leave a mess behind (other
    ///     players still in the world, chat, ids drawn, the clock and the random numbers moved, real time passing), run
    ///     it again: <see cref="FakeWorld.Reset"/> must clean all of that up, as it must when another test ran first;</item>
    ///   <item><see cref="AfterAScene_TheResetLeavesNoStaticStateBehind"/>: every static collection of the server is as
    ///     big after the scene and a reset as it was after a reset before the scene (a guard for statics a module adds
    ///     later without a reset).</item>
    /// </list>
    /// The test order itself is covered by the runner: <c>TEST_ORDER=reverse</c> (Framework/TestRunner.cs) runs every
    /// test in reverse, and goldens are recorded both ways before they are frozen.
    /// </summary>
    public sealed class DeterminismTests : IDisposable
    {
        public void Dispose()
        {
            // Leave the process as production code expects it, whatever a test did.
            FakeWorld.Reset();
        }

        private const ulong AlphaGuid = 0x7D00_0001, BravoGuid = 0x7D00_0002;

        /// <summary>The scene; returns a transcript of everything the two clients were sent (hex, per tick).</summary>
        private static string Scene()
        {
            var transcript = new StringBuilder();
            using var world = new FakeWorld(deterministic: true);
            WorldSession alpha = world.Session(AlphaGuid, "Alpha");
            WorldSession bravo = world.Session(BravoGuid, "Bravo");
            var both = new[] { alpha, bravo };

            void Record(string step)
            {
                foreach (WorldSession s in both)
                    foreach (byte[] packet in FakeWorld.Drain(s))
                        transcript.Append(step).Append(' ').Append(s.Player.CharacterName).Append(": ").AppendLine(Convert.ToHexString(packet));
            }

            Determinism.Inline(() =>
            {
                // In the world, loading screens down, shown to each other (AddLightweightPc and equipment), as
                // PlayerManager.Enter / LoadingScreenLeft do it; Enter itself also reads the database, which tests have not.
                foreach (WorldSession s in both)
                    InWorld(s);
                Introduce(alpha, bravo);
                Introduce(bravo, alpha);
                Record("loaded");

                for (int tick = 1; tick <= 24; tick++)
                {
                    world.Advance(250);
                    // Walking: a movement update (type 2) on the position channel, each a little further.
                    FakeWorld.Feed(alpha, Movement(new Vector3(10f + tick * 0.5f, 20f, 30f), new Vector3(2f, 0f, 0f)), Channel.PositionUpdate);
                    FakeWorld.Feed(bravo, Movement(new Vector3(12f, 20f, 30f - tick * 0.25f), new Vector3(0f, 0f, -1f)), Channel.PositionUpdate);
                    if (tick % 8 == 0)
                        FakeWorld.Feed(alpha, ZoneWire.Of<KeepAlive>(w => w.Write((uint)(tick * 250))));
                    // Clock sync (0xC3): answered with the server's millisecond clock (ServerClock, through GameClock).
                    FakeWorld.Feed(bravo, ZoneWire.Of<Synchronization>(Wire.Write(new Synchronization { ClientSendTime = (ulong)tick, ClientTime = (ulong)tick })));
                    // A /random 1-1000 (Command 0x1E sub 0x5B): rolled by the server (GameRandom), seen by both.
                    if (tick == 3 || tick == 20)
                        FakeWorld.Feed(alpha, ZoneWire.Of<CommandRandomRequest>(Wire.Write(w => { w.Write(1u); w.Write(1000u); w.Write(0ul); w.Write(1u); })));
                    // Energy and stamina (their sequence numbers follow the server clock).
                    if (tick == 10)
                        CharacterResources.SendInitial(alpha.Player);
                    if (tick == 6)
                        FakeWorld.Feed(alpha, Say("hello Bravo"));
                    if (tick == 15)
                        FakeWorld.Feed(bravo, Say("hi Alpha"));
                    Tick();
                    Record($"tick {tick}");
                }
            });
            // No PlayerManager.Leave: it reads the database (friends); the next FakeWorld's reset takes the players out.
            return transcript.ToString();
        }

        /// <summary>A player in the world with its loading screen down (PlayerManager's own list; Enter needs the database).</summary>
        private static void InWorld(WorldSession session)
        {
            session.Player.LoadingScreenDown = true;
            PlayerManager.PlayersForTests.Add(session.Player);
        }

        private static void Introduce(WorldSession viewer, WorldSession subject)
            => Private.Call(typeof(PlayerManager), "Introduce", viewer, subject);

        /// <summary>The world-thread systems that need nothing but the players (the game-table and terrain ones need data
        /// the tests do not load), in the order the server's tick runs them (WorldServer HostedService).</summary>
        private static void Tick()
        {
            Crafting.Update();
            Achievements.Update();
            BuildModeHolster.Update();
            Health.Update();
            Buffs.Update();
            Pets.Update();
            Groups.Update();
            HeroicMovement.Update();
            WorldNpcs.Update();
            Statuses.Update();
            Teleport.Update();
            MovementEffects.Update();
            Abilities.Update();
            TravelQueue.Update();
            Kicks.Update();
            PlayerManager.Update();
            OverflowExpiry.Update();
        }

        /// <summary>A say line (Chat 0x13 sub 1: kind 0, channel Say, no target, two empty name blocks, the text).</summary>
        private static byte[] Say(string text)
            => ZoneWire.Of(ZoneMessageOpcode.ChatBase, Wire.Write(w =>
            {
                w.Write((ushort)1);     // the u16 sub (Chat 0x13 sub 1), then the line
                w.Write((ushort)0);
                w.Write(Chat.Say);
                w.Write(0ul);
                w.Write(0ul);
                for (int name = 0; name < 2; name++)
                {
                    w.Write(0u);
                    w.Write(0u);
                    w.Write(0u);
                    w.Write("");
                    w.Write("");
                }
                w.Write(text);
            }));

        /// <summary>
        /// A movement update of type 2 (position and velocity) as the client sends it on the position channel: the type
        /// byte, five header bytes, then the position (2 decimals) and the velocity (5 decimals) as the client's packed
        /// signed integers (bit 0 sign, bits 1-2 extra bytes, the magnitude above; see Protocol/Movement/MovementPacking.cs).
        /// </summary>
        private static byte[] Movement(Vector3 position, Vector3 velocity)
        {
            var bytes = new List<byte> { 0x02, 0, 0, 0, 0, 0 };
            foreach (float v in new[] { position.X, position.Y, position.Z })
                Packed(bytes, (int)MathF.Round(v * 100f));
            foreach (float v in new[] { velocity.X, velocity.Y, velocity.Z })
                Packed(bytes, (int)MathF.Round(v * 100_000f));
            return bytes.ToArray();
        }

        private static void Packed(List<byte> bytes, int value)
        {
            uint magnitude = (uint)Math.Abs(value);
            int extra = magnitude < 1u << 5 ? 0 : magnitude < 1u << 13 ? 1 : magnitude < 1u << 21 ? 2 : 3;
            uint raw = magnitude << 3 | (uint)extra << 1 | (value < 0 ? 1u : 0u);
            for (int i = 0; i <= extra; i++)
                bytes.Add((byte)(raw >> (8 * i)));
        }

        /// <summary>Things another test might leave behind: players still in the world, chat, ids drawn, clock and dice moved.</summary>
        private static void Mess()
        {
            var world = new FakeWorld();   // not disposed on purpose: its sessions stay in the world
            for (ulong guid = 0x7E00_0001; guid <= 0x7E00_0003; guid++)
            {
                WorldSession s = world.Session(guid, $"Stray{guid & 0xF}");
                InWorld(s);
                FakeWorld.Feed(s, Say("left over"));
                FakeWorld.Feed(s, Movement(new Vector3(11f, 20f, 31f), Vector3.Zero), Channel.PositionUpdate);
            }
            for (int i = 0; i < 5; i++)
            {
                TransientIds.Next();
                Projectiles.NewId();
                GameRandom.Shared.Next();
            }
            Thread.Sleep(30);
            Tick();
            Determinism.Seed(99);
            Determinism.UseManualClock(new DateTime(2030, 6, 1, 0, 0, 0, DateTimeKind.Utc), tickStart: 77);
            Tick();
        }

        [Fact]
        public void TheSameScene_TwiceInARow_SendsTheSameBytes()
        {
            string first = Scene();
            string second = Scene();
            AssertSame(first, second);
            // Not an empty proof: both clients were shown each other, saw the walking and heard the chat.
            Assert.Contains("loaded Alpha:", first);
            Assert.Contains("loaded Bravo:", first);
            Assert.Contains(Convert.ToHexString(Encoding.UTF8.GetBytes("hello Bravo")), first);
            Assert.Contains(Convert.ToHexString(Encoding.UTF8.GetBytes("hi Alpha")), first);
            string[] lines = first.Split('\n');
            Assert.True(lines.Count(l => l.StartsWith("tick ")) >= 24, "movement reached the other client every tick");
            Assert.Equal(24, lines.Count(l => l.StartsWith("tick ") && l.Contains(" Bravo: C300")), "a clock sync answer every tick");
            Assert.Equal(4, lines.Count(l => l.Contains(": 1E005B00")), "two rolls, each seen by both");
        }

        [Fact]
        public void TheSameScene_AfterOtherWork_SendsTheSameBytes()
        {
            string clean = Scene();
            Mess();
            AssertSame(clean, Scene());
        }

        [Fact]
        public void AfterAScene_TheResetLeavesNoStaticStateBehind()
        {
            FakeWorld.Reset(deterministic: true);
            Dictionary<string, int> before = StaticCollectionSizes();
            Scene();
            Mess();
            FakeWorld.Reset(deterministic: true);
            Dictionary<string, int> after = StaticCollectionSizes();
            List<string> grown = after.Where(f => f.Value != before.GetValueOrDefault(f.Key) && !FilledOnFirstUse.Contains(f.Key))
                .Select(f => $"{f.Key}: {before.GetValueOrDefault(f.Key)} -> {f.Value}").ToList();
            Assert.True(grown.Count == 0, "static collections that a reset does not put back (give their module a ResetForTests, "
                + "Support/WorldReset.cs, or list them in FilledOnFirstUse if they are a cache of tables):\n  " + string.Join("\n  ", grown));
        }

        /// <summary>
        /// Static collections that legitimately grow on first use and keep what they hold: caches built from tables or
        /// configuration, not game state. Empty until the scene needs something; a reset rightly leaves them.
        /// </summary>
        private static readonly HashSet<string> FilledOnFirstUse = new(StringComparer.Ordinal)
        {
        };

        /// <summary>
        /// The size of every static collection field of the game assemblies (WorldServer, EnvServer.Core, Shared, Protocol),
        /// keyed "Type.field". Read by reflection on purpose: the point is to see fields nobody listed.
        /// </summary>
        private static Dictionary<string, int> StaticCollectionSizes()
        {
            var sizes = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Assembly assembly in new[] { typeof(WorldSession).Assembly, typeof(LandmarkEmulator.EnvServer.Terrain.TerrainStore).Assembly,
                typeof(GameClock).Assembly, ProtocolAssembly.Assembly })
                foreach (Type type in assembly.GetTypes())
                {
                    if (type.ContainsGenericParameters)
                        continue;
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (field.IsLiteral || field.GetCustomAttribute<ThreadStaticAttribute>() != null || field.FieldType.IsArray)
                            continue;
                        object value;
                        try
                        {
                            value = field.GetValue(null);
                        }
                        catch (TargetInvocationException)
                        {
                            continue;   // a type whose static constructor needs data the tests do not load
                        }
                        int? count = value switch
                        {
                            ICollection c => c.Count,
                            IEnumerable e when field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(System.Runtime.CompilerServices.ConditionalWeakTable<,>)
                                => e.Cast<object>().Count(),
                            _ => null,
                        };
                        if (count is int n)
                            sizes[$"{type.FullName}.{field.Name}"] = n;
                    }
                }
            return sizes;
        }

        private static void AssertSame(string expected, string actual)
        {
            if (expected == actual)
                return;
            string[] a = expected.Split('\n'), b = actual.Split('\n');
            int line = 0;
            while (line < a.Length && line < b.Length && a[line] == b[line])
                line++;
            Assert.Fail($"the scene sent different bytes the second time; first difference at line {line + 1}:\n"
                + $"  first:  {(line < a.Length ? a[line] : "(end)")}\n  second: {(line < b.Length ? b[line] : "(end)")}");
        }
    }
}
