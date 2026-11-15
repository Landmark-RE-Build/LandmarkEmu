namespace LandmarkEmulator.Tests.Ticks
{
    /// <summary>
    /// World-tick goldens (the rework's step 1b-ticks, docs/refactor-plan.md; Golden/Ticks/README.md): small populated
    /// scenes driven through the server's own tick (<see cref="WorldTick"/>, HostedService's system list in its order)
    /// on the manual clock, recording every packet both clients receive and the tick it arrives in
    /// (<see cref="TickScene"/>).
    ///
    /// <para><b>Why.</b> The packet goldens of the other recordings pin what one handler answers to one packet. These pin
    /// what the world does by itself over time: streaming as players move (placed props, trees, creatures, the other
    /// player), the creature AI, deaths and respawns, the re-zone hold, and the order a session's flush sends things in.
    /// That behaviour is spread over many systems and timers, which the rework moves between classes and threads; a
    /// golden here fails when a step changes what goes out, its order, or the tick it goes out in.</para>
    ///
    /// <para><b>Files.</b> <c>Golden/Ticks/&lt;Scene&gt;/timeline.txt</c> (per tick: packet indices and opcode bytes per
    /// client, with the scene's notes as <c>==</c> lines) and <c>Golden/Ticks/&lt;Scene&gt;/&lt;Player&gt;.hex</c> (every
    /// whole wire packet that client got, in order). Re-record only on unchanged product code:
    /// <code>GOLDEN_RECORD=1 TEST_FILTER=WorldTickGoldenTests tools/refactor/buildq.sh test
    /// TEST_ORDER=reverse tools/refactor/buildq.sh test      # must pass without changing a file</code>
    /// (LandmarkEmulator.Tests/Golden/README.md).</para>
    ///
    /// <para>Every scene runs on landscape <see cref="TickScene.Zone"/> with flat ground, its stream ranges set small
    /// (props 160 m, trees 128 m; creatures have their fixed 120 m) so a short walk crosses region edges and the files
    /// stay small. <see cref="EveryScene_RunsTheSameTwice"/> runs each scene twice in one process and compares the
    /// bytes, so a scene that is not repeatable fails there with a clear message rather than as a flaky golden.</para>
    /// </summary>
    public sealed class WorldTickGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        private const ulong AlphaGuid = 0x7D20_0001, BravoGuid = 0x7D20_0002;

        /// <summary>Where Alpha starts (Bravo a few metres east of it): inside region (15, 15) of every 64 m grid.</summary>
        private static readonly Vector3 Start = new(1000f, TickScene.GroundY, 1000f);

        private static TickScene NewScene() => new(c =>
        {
            c.PropStreamRange = 160f;
            c.TreeStreamRange = 128f;
        });

        /// <summary>A row of twelve placed props every 50 m along x (850-1400 m), 10 m north of the start.</summary>
        private static void PlaceRowOfProps(TickScene scene)
        {
            for (int i = 0; i < 12; i++)
                scene.PlaceProp(0x7E50_0000ul + (ulong)i, 1, new Vector3(850f + i * 50f, TickScene.GroundY, 1010f));
        }

        // ------------------------------------------------------------------------------------------------ scenes

        /// <summary>
        /// Streaming: both players in, each sent the props, trees and creatures around them and each other; Bravo walks
        /// 200 m east at 10 m/s (props, trees and the creature regions ahead stream in, those behind drop out; Alpha sees
        /// every step), stands, and walks back while Alpha walks a little south. Two kobolds: one beside the start, one
        /// 240 m east that Bravo walks into view of.
        /// </summary>
        private static TickRecording Streaming()
        {
            using var scene = NewScene();
            Determinism.Inline(() =>
            {
                PlaceRowOfProps(scene);
                WorldSession alpha = scene.AddPlayer(AlphaGuid, "Alpha", Start);
                WorldSession bravo = scene.AddPlayer(BravoGuid, "Bravo", Start + new Vector3(8f, 0f, 0f));
                scene.SpawnCreature(alpha, 20f, 6f);
                scene.SpawnCreature(alpha, 240f, -4f);
                scene.Note("both players in, standing");
                scene.Ticks(8);
                scene.Note("Bravo walks east 200 m at 10 m/s");
                Vector3 b = Start + new Vector3(8f, 0f, 0f);
                scene.Ticks(80, each: _ =>
                {
                    b += new Vector3(2.5f, 0f, 0f);
                    scene.Move(bravo, b, new Vector3(10f, 0f, 0f));
                });
                scene.Note("Bravo stands");
                scene.Ticks(8);
                scene.Note("Bravo walks back west 200 m; Alpha walks 30 m south at 3 m/s");
                Vector3 a = Start;
                scene.Ticks(80, each: i =>
                {
                    b -= new Vector3(2.5f, 0f, 0f);
                    scene.Move(bravo, b, new Vector3(-10f, 0f, 0f));
                    if (i < 40)
                    {
                        a -= new Vector3(0f, 0f, 0.75f);
                        scene.Move(alpha, a, new Vector3(0f, 0f, -3f));
                    }
                });
                scene.Note("both stand");
                scene.Ticks(8);
            });
            return scene.Recording();
        }

        /// <summary>
        /// Creature AI, combat, death and respawn: a kobold 9 m from Alpha (inside its 12 m aggro range) wanders, turns on
        /// Alpha, chases and hits it every 2 s; Bravo watches from 30 m. Alpha hits it (the weapon-damage entry
        /// Creatures.Damage) until it dies; it is removed, and 3 minutes later (1 s ticks) respawns for both viewers and
        /// goes for Alpha again.
        /// </summary>
        private static TickRecording CreatureLife()
        {
            using var scene = NewScene();
            Determinism.Inline(() =>
            {
                PlaceRowOfProps(scene);
                WorldSession alpha = scene.AddPlayer(AlphaGuid, "Alpha", Start);
                scene.AddPlayer(BravoGuid, "Bravo", Start + new Vector3(-30f, 0f, 0f));
                scene.SpawnCreature(alpha, 9f, 0f);
                ulong kobold = Creatures.NearestGuid(alpha.Player, 20f);
                Assert.NotEqual(0ul, kobold);
                scene.Note("a kobold 9 m from Alpha: aggro, chase, attacks");
                scene.Ticks(24);
                scene.Note("Alpha hits it (40 a hit, one hit a second) until it dies");
                for (int i = 0; i < 20 && Creatures.PositionOfGuid(kobold) != null; i++)
                {
                    scene.During(() => Creatures.Damage(alpha.Player, kobold, 40, ranged: false));
                    scene.Ticks(4);
                }
                Assert.Null(Creatures.PositionOfGuid(kobold));
                scene.Note("dead: 3 minutes until it respawns (1 s ticks)");
                scene.Ticks(190, 1000);
                Assert.NotNull(Creatures.PositionOfGuid(kobold));
                scene.Note("back: 2 s of 250 ms ticks");
                scene.Ticks(8);
            });
            return scene.Recording();
        }

        /// <summary>
        /// Trees under the default respawn model (min / max per pool, ProceduralRespawn "minmax"): a small island (ground
        /// within 200 m of the start) whose tree census has just finished; the first tick takes it in and rolls the first
        /// population, the trees stream to both players (Bravo 10 m from Alpha). Alpha walks to the trees of the most
        /// common model nearby and fells them one after another (Gathering.Chop, one swing a second), each felled tree a
        /// removal for both, until its pool is below its minimum and a respawn is queued; 31 minutes later (10 s ticks)
        /// a tree of that model stands again at another free spot of the island and is sent to both.
        /// </summary>
        private static TickRecording TreeFelling()
        {
            using var scene = new TickScene(groundRadius: 200f, treeCensus: true);
            Determinism.Inline(() =>
            {
                WorldSession alpha = scene.AddPlayer(AlphaGuid, "Alpha", Start);
                scene.AddPlayer(BravoGuid, "Bravo", Start + new Vector3(10f, 0f, 0f));
                scene.Note("the census is taken in (first tick), the island's trees stream (the next stream tick, a second later)");
                scene.Ticks(8);
                List<(ulong Guid, Vector3 At, uint Model)> near = TickScene.TreesNear(Start, 100f);
                uint model = near.GroupBy(t => t.Model).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
                Vector3 at = Start;
                foreach ((ulong guid, Vector3 tree, _) in near.Where(t => t.Model == model)
                    .OrderBy(t => Vector2.Distance(new Vector2(t.At.X, t.At.Z), new Vector2(Start.X, Start.Z))).ThenBy(t => t.Guid))
                {
                    scene.Note($"Alpha walks to a tree of model {model} and fells it");
                    WalkTo(scene, alpha, ref at, new Vector3(tree.X + 2f, TickScene.GroundY, tree.Z));
                    Fell(scene, alpha, guid, tree);
                    if (TickScene.QueuedTreeRespawns > 0)
                        break;
                }
                Assert.True(TickScene.QueuedTreeRespawns > 0, "the pool went below its minimum: a respawn is queued");
                scene.Note("31 minutes (10 s ticks): the respawn stands at another free spot");
                scene.Ticks(186, 10_000);
                Assert.Equal(0, TickScene.QueuedTreeRespawns);
            });
            return scene.Recording();
        }

        /// <summary>
        /// Trees under the in-place model (ProceduralRespawn "inplace", the older one a server can still choose): Alpha
        /// fells the tree nearest the start, Bravo watching; 31 minutes later (10 s ticks) it regrows where it stood and
        /// is sent to both again.
        /// </summary>
        private static TickRecording TreeRegrowsInPlace()
        {
            using var scene = NewScene();
            Determinism.Inline(() =>
            {
                scene.UseTreeRespawn(Gathering.RespawnModel.InPlace);
                WorldSession alpha = scene.AddPlayer(AlphaGuid, "Alpha", Start);
                scene.AddPlayer(BravoGuid, "Bravo", Start + new Vector3(10f, 0f, 0f));
                scene.Ticks(4);
                (ulong guid, Vector3 tree, _) = TickScene.TreesNear(Start, 100f)
                    .OrderBy(t => Vector2.Distance(new Vector2(t.At.X, t.At.Z), new Vector2(Start.X, Start.Z))).ThenBy(t => t.Guid).First();
                scene.Note("Alpha walks to the nearest tree and fells it");
                Vector3 at = Start;
                WalkTo(scene, alpha, ref at, new Vector3(tree.X + 2f, TickScene.GroundY, tree.Z));
                Fell(scene, alpha, guid, tree);
                scene.Note("31 minutes (10 s ticks): it regrows in place");
                scene.Ticks(186, 10_000);
                Assert.True(TickScene.TreesNear(tree, 1f).Any(t => t.Guid == guid), "the tree stands again");
            });
            return scene.Recording();
        }

        /// <summary>Walks a player to a point at 10 m/s (one movement update per 250 ms tick), then one standing update.</summary>
        private static void WalkTo(TickScene scene, WorldSession who, ref Vector3 at, Vector3 to)
        {
            while (Vector3.Distance(at, to) > 2.5f)
            {
                Vector3 step = Vector3.Normalize(to - at) * 2.5f;
                at += step;
                scene.Move(who, at, step * 4f);
                scene.Tick();
            }
            at = to;
            scene.Move(who, at, Vector3.Zero);
            scene.Tick();
        }

        /// <summary>Swings at a tree once a second (Gathering.Chop with the aim point at its base) until it is down.</summary>
        private static void Fell(TickScene scene, WorldSession who, ulong guid, Vector3 tree)
        {
            for (int swing = 0; swing < 20 && TickScene.TreesNear(tree, 1f).Any(t => t.Guid == guid); swing++)
            {
                scene.During(() => Gathering.Chop(who.Player, 0, tree));
                scene.Ticks(4);
            }
            Assert.False(TickScene.TreesNear(tree, 1f).Any(t => t.Guid == guid), "the tree is down");
        }

        /// <summary>
        /// The re-zone hold: in one tick Alpha says something to Bravo and Bravo is teleported 300 m (a re-zone:
        /// ClientBeginZoning queued behind the chat already in Bravo's queue). While it loads, nothing streams to Bravo;
        /// a second teleport retargets the re-zone in flight. Bravo's ClientIsReady ends the load (zone-in), the retarget
        /// goes out a second later as a new re-zone, Bravo is ready again, its loading screen drops (ClientLoading 0: the
        /// held props, Alpha, and once its first position update arrives, trees and creatures), and a short 20 m move
        /// (TeleportToLocation in place) settles after a second.
        /// </summary>
        private static TickRecording Rezone()
        {
            using var scene = NewScene();
            Determinism.Inline(() =>
            {
                PlaceRowOfProps(scene);
                WorldSession alpha = scene.AddPlayer(AlphaGuid, "Alpha", Start);
                WorldSession bravo = scene.AddPlayer(BravoGuid, "Bravo", Start + new Vector3(8f, 0f, 0f));
                bravo.Player.ReadySent = true;   // logged in long ago: its next ClientIsReady ends a re-zone
                scene.SpawnCreature(alpha, 20f, 6f);
                scene.Ticks(4);
                scene.Note("Alpha says something; in the same tick Bravo is teleported 300 m (a re-zone)");
                Vector3 far = Start + new Vector3(300f, 0f, 40f);
                scene.Client(alpha, Say("hello Bravo"));
                scene.During(() => Teleport.To(bravo.Player, far));
                scene.Ticks(4);
                scene.Note("while it loads, a second teleport 20 m on (retargets the re-zone in flight)");
                Vector3 retarget = far + new Vector3(20f, 0f, 0f);
                scene.During(() => Teleport.To(bravo.Player, retarget));
                scene.Ticks(8);
                scene.Note("Bravo's client is ready (ClientIsReady): zone-in, then the retarget re-zones a second later");
                scene.Client(bravo, TickScene.Ready());
                scene.Ticks(8);
                scene.Note("ready again after the second re-zone, then its loading screen drops");
                scene.Client(bravo, TickScene.Ready());
                scene.Ticks(4);
                scene.Client(bravo, TickScene.Loading(0));
                scene.Ticks(4);
                scene.Note("Bravo's first position update at the arrival: the arrival ends, trees and creatures stream");
                scene.Move(bravo, retarget, Vector3.Zero);
                scene.Ticks(8);
                scene.Note("a short move (20 m: TeleportToLocation in place) and its 1 s settle");
                Vector3 hop = retarget + new Vector3(20f, 0f, 0f);
                scene.During(() => Teleport.To(bravo.Player, hop));
                scene.Ticks(4);
                scene.Move(bravo, hop, Vector3.Zero);
                scene.Ticks(8);
            });
            return scene.Recording();
        }

        /// <summary>
        /// The order of one session's flush (WorldSession.Flush): its queued events first (in order; an event whose task
        /// has not finished holds the ones behind it), then the raw packets, then the other players' movement, then the
        /// packet queue. In one tick Bravo gets a chat line (queued), a raw packet, Alpha's movement and two events, the
        /// first waiting on an unfinished task; the task finishes before the next tick, whose flush runs both events.
        /// </summary>
        private static TickRecording FlushOrder()
        {
            using var scene = NewScene();
            Determinism.Inline(() =>
            {
                WorldSession alpha = scene.AddPlayer(AlphaGuid, "Alpha", Start);
                WorldSession bravo = scene.AddPlayer(BravoGuid, "Bravo", Start + new Vector3(8f, 0f, 0f));
                scene.Ticks(2);
                var later = new TaskCompletionSource<int>();
                scene.Note("one tick: a chat line, a raw packet, Alpha's movement, an event on an unfinished task and one behind it");
                scene.Client(alpha, Say("first"));
                scene.Move(alpha, Start + new Vector3(1f, 0f, 0f), new Vector3(4f, 0f, 0f));
                scene.During(() =>
                {
                    bravo.SendRaw(new byte[] { 0x26, 0x00, 0x7F, 0x00, 0x00, 0x00 });
                    bravo.EnqueueEvent(new LandmarkEmulator.Shared.Game.Events.TaskGenericEvent<int>(later.Task,
                        n => bravo.SendRaw(new byte[] { 0xEE, (byte)n })));
                    bravo.EnqueueEvent(new LandmarkEmulator.Shared.Game.Events.TaskGenericEvent<int>(Task.FromResult(8),
                        n => bravo.SendRaw(new byte[] { 0xEE, (byte)n })));
                });
                scene.Tick();
                scene.Note("the task finishes: both events run at the next flush, in order");
                later.SetResult(7);
                scene.Ticks(2);
            });
            return scene.Recording();
        }

        // ------------------------------------------------------------------------------------------------ goldens

        [Fact]
        public void Streaming_TwoPlayersWalkThroughAPopulatedArea()
            => Streaming().Match("Streaming", "Two players walk through props, trees and creatures (WorldTickGoldenTests.Streaming).");

        [Fact]
        public void Creatures_AiCombatDeathAndRespawn()
            => CreatureLife().Match("Creatures", "A kobold's AI, its fight with Alpha, death and respawn (WorldTickGoldenTests.CreatureLife).");

        [Fact]
        public void Trees_FelledBelowThePoolMinimum_RespawnElsewhere()
            => TreeFelling().Match("Trees/MinMax", "Trees felled until their pool is below its minimum, one respawn (WorldTickGoldenTests.TreeFelling).");

        [Fact]
        public void Trees_InPlaceModel_RegrowWhereTheyStood()
            => TreeRegrowsInPlace().Match("Trees/InPlace", "A tree felled and regrown in place (WorldTickGoldenTests.TreeRegrowsInPlace).");

        [Fact]
        public void Rezone_HoldsTheStreamsWhilePacketsAreQueued()
            => Rezone().Match("Rezone", "Bravo re-zones twice and moves in place (WorldTickGoldenTests.Rezone).");

        [Fact]
        public void Flush_SendsEventsRawMovementThenTheQueue()
            => FlushOrder().Match("Flush", "The order of one session's flush (WorldTickGoldenTests.FlushOrder).");

        /// <summary>
        /// Each scene twice in a row in this process, byte for byte: what makes its golden stable (nothing it sends may
        /// depend on the clock, random numbers, ids or state from an earlier run).
        /// </summary>
        [Fact]
        public void EveryScene_RunsTheSameTwice()
        {
            foreach ((string name, Func<TickRecording> scene) in new (string, Func<TickRecording>)[]
            {
                ("Streaming", Streaming), ("Creatures", CreatureLife), ("Trees/MinMax", TreeFelling), ("Trees/InPlace", TreeRegrowsInPlace), ("Rezone", Rezone), ("Flush", FlushOrder)
            })
            {
                string first = scene().Dump(), second = scene().Dump();
                if (first == second)
                    continue;
                string[] a = first.Split('\n'), b = second.Split('\n');
                int line = 0;
                while (line < a.Length && line < b.Length && a[line] == b[line])
                    line++;
                Assert.Fail($"scene {name} differs on its second run at line {line + 1}:\n  first:  "
                    + $"{(line < a.Length ? a[line] : "(end)")}\n  second: {(line < b.Length ? b[line] : "(end)")}");
            }
        }

        // ------------------------------------------------------------------------------------------------ helpers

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
    }
}
