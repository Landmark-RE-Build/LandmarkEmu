namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// A small populated world driven tick by tick on the manual clock, recording what every client is sent: the
    /// harness of the world-tick goldens (Ticks/WorldTickGoldenTests.cs; the rework's step 1b-ticks,
    /// docs/refactor-plan.md; Golden/Ticks/README.md).
    ///
    /// <para><b>What it sets up.</b> A deterministic <see cref="FakeWorld"/> (manual clock, seeded random numbers, every
    /// module's run-time state reset), on a landscape id no real data uses (<see cref="Zone"/>) with a flat test ground
    /// at <see cref="GroundY"/>:
    /// <list type="bullet">
    ///   <item>the ground: <c>TerrainHeights.TestGround</c> gives the height, and a tiny stand-in height grid is listed
    ///     for this landscape and the home continent, because the tree and creature ticks only run when
    ///     <c>TerrainHeights.Loaded</c> / <c>Has(zone)</c> say a baked grid exists (the server loads them from
    ///     gameData/TerrainHeights*.bin, which the tests do not ship). Both are taken out again on Dispose;</item>
    ///   <item>trees: the tree generator itself (Gathering's region generator, seeded by region), with the landscape
    ///     marked as counted (a population saved earlier) or its census just finished (<c>treeCensus</c>), so the first
    ///     visit never waits for the background census thread; the default respawn model and tree health model;</item>
    ///   <item>placed props (<see cref="PlaceProp"/>) and creatures (<see cref="SpawnCreature"/>, the dev spawn the
    ///     server's "spawn" command uses);</item>
    ///   <item>players (<see cref="AddPlayer"/>): in the world with their loading screen down, as PlayerManager.Enter
    ///     leaves them (Enter itself reads the database, which tests have not), introduced to each other.</item>
    /// </list></para>
    ///
    /// <para><b>What a tick is.</b> <see cref="Tick"/> moves the clock (timers that fall due run, on the test thread:
    /// <see cref="Determinism.Inline"/>), then runs the server's tick (<see cref="WorldTick.Run"/>: every system in
    /// HostedService's order). In its network step the client packets and actions queued for this tick
    /// (<see cref="Client"/>, <see cref="During"/>) are handed in first, in the order they were queued, then every
    /// session is flushed (<see cref="FakeWorld.Drain"/>) in the order the players were added: GatewayLink.Update's order
    /// (its work queue, then each session's Flush). Everything each client received is kept, packet by packet, with the
    /// tick it arrived in.</para>
    ///
    /// <para><b>What is recorded.</b> <see cref="Recording"/>, whose <see cref="TickRecording.Match"/> writes / compares,
    /// under <c>Golden/Ticks/&lt;scene&gt;/</c>:
    /// one packet golden per player (<c>&lt;Name&gt;.hex</c>: every whole wire packet the client got, in order) and the
    /// timeline (<c>timeline.txt</c>: per tick, which packets each client got, by index and opcode bytes, with the scene's
    /// notes). The packet goldens pin the bytes and their order; the timeline pins in which tick each one went out, so a
    /// packet that moves one tick later (a changed system order or timer) fails too.</para>
    /// </summary>
    internal sealed class TickScene : IDisposable
    {
        /// <summary>The scene's landscape: an id no real data uses, so no table, terrain store or saved state has it.</summary>
        public const uint Zone = 9950;

        /// <summary>The flat test ground's height (well above the 1,002 m sea level the creature spawns check).</summary>
        public const float GroundY = 1010f;

        public FakeWorld World { get; }

        /// <summary>The players in the order they were added (their flush order in the network step).</summary>
        public IReadOnlyList<WorldSession> Players => players;

        /// <summary>Ticks run so far.</summary>
        public int TickCount { get; private set; }

        private readonly List<WorldSession> players = new();
        private readonly Dictionary<WorldSession, List<byte[]>> received = new();
        private readonly List<Action> pending = new();
        private readonly StringBuilder timeline = new();
        private readonly List<uint> addedGrids = new();
        private readonly List<Props.PlacedProp> placed = new();
        private readonly Dictionary<uint, uint> previousChests;
        private readonly HashSet<uint> previousCreatureProps;
        private readonly List<(uint Row, uint Max)> previousLifeRows;
        private readonly IEnvironmentServer previousEnvironment;
        private readonly Dictionary<uint, uint> previousEquipSlots;
        private readonly Dictionary<uint, (bool Had, StoryTools.Kind Kind)> replacedKinds = new();
        private readonly Gathering.TreeHealthModel previousTreeHealth;
        private long elapsedMs;

        private readonly object previousContent;
        private readonly string previousBakedRoot, previousOverrideRoot;

        // The private game state this harness reads and sets is reached through the internal *ForTests seams
        // (LandmarkEmulator.WorldServer's and EnvServer.Core's *.TestSeams.cs files), named at compile time. One place
        // still uses reflection: TerrainHeights' grid type is a private nested class, so the stand-in grid of ListGrid is
        // built on it by reflection (its seam is the table as a non-generic IDictionary).

        /// <summary>The middle of the ground when it has an edge (<c>groundRadius</c>); the scenes start here.</summary>
        public static readonly Vector3 GroundCentre = new(1000f, GroundY, 1000f);

        /// <param name="configure">World settings for this scene (restored with the world on Dispose).</param>
        /// <param name="groundRadius">0: flat ground everywhere on the landscape. Otherwise the ground (and so the trees)
        /// ends this far (horizontally) from <see cref="GroundCentre"/>: an island small enough that its tree pools have a
        /// handful of trees each (see <see cref="RunTreeCensus"/>).</param>
        /// <param name="treeCensus">How the landscape's trees count as counted (Gathering's min / max respawn model):
        /// false = as after a restart, the population saved earlier (its generator marked as rolled: the trees stream at
        /// once) with its census not finished (no census thread, no respawns); true = the census has just finished
        /// (<see cref="RunTreeCensus"/>).</param>
        public TickScene(Action<WorldServerConfiguration> configure = null, float groundRadius = 0f, bool treeCensus = false)
        {
            World = new FakeWorld(configure, deterministic: true);

            // The ground.
            TerrainHeights.TestGround = (x, z, zone) => zone == Zone
                && (groundRadius <= 0f || Vector2.Distance(new Vector2(x, z), new Vector2(GroundCentre.X, GroundCentre.Z)) <= groundRadius)
                ? GroundY : null;
            ListGrid(TerrainStore.HomeContinent);
            ListGrid(Zone);

            if (treeCensus)
                RunTreeCensus();
            else
            {
                // Trees: the landscape's population counts as saved earlier with the current generator (so its trees stream
                // at once), and its census as already requested: Gathering.AwaitCensus would otherwise start the census
                // thread on the first visit, whose result the world tick takes in whenever the thread is done, a tick
                // that is not the test's (and possibly in a later test). So no census runs and no respawn is queued, as
                // on a server between a restart and the end of the landscape's census.
                lock (Gathering.SyncForTests)
                {
                    Gathering.RolledForTests[Zone] = Gathering.GeneratorForTests;
                    Gathering.CensusRequestedForTests.Add(Zone);
                }
            }

            // The server's defaults for the tree models (settings ProceduralRespawn, TreeHealth), whatever a test set
            // before; a scene may switch the respawn model (UseTreeRespawn). Restored on Dispose.
            UseTreeRespawn(Gathering.RespawnModel.MinMax);
            previousTreeHealth = Gathering.TreeHealth;
            Gathering.TreeHealth = Gathering.TreeHealthModel.Health;

            // Tables a prop spawn and a creature's life read, which the tests do not load: no chest props, no creature
            // props, one Life row (Resources.txt), as the rule tests set them; always these, so what another test left
            // there cannot change the scene. Restored on Dispose.
            previousChests = Chests.ChestPropsForTests;
            Chests.ChestPropsForTests = new Dictionary<uint, uint>();
            previousCreatureProps = StoryTools.CreaturePropsForTests;
            StoryTools.CreaturePropsForTests = new HashSet<uint>();
            previousLifeRows = Creatures.LifeRowsForTests;
            Creatures.LifeRowsForTests = new List<(uint Row, uint Max)> { (4, 100000) };

            // The content tables (loot a kill drops, ContentTables) as a server loads them at start: the baked tables
            // shipped with the build (Resources/Content, copied beside the tests), no host overrides. Without this a
            // kill dropped loot or not depending on whether another test had loaded them. Restored on Dispose.
            previousContent = ContentTables.CurrentForTests;
            (previousBakedRoot, previousOverrideRoot) = (ContentTables.BakedRootOverride, ContentTables.OverrideRootOverride);
            ContentTables.BakedRootOverride = null;
            ContentTables.OverrideRootOverride = Path.Combine(AppContext.BaseDirectory, "no-content-overrides");
            string contentError = ContentTables.Reload();
            if (contentError != null)
                throw new InvalidOperationException($"The baked content tables did not load: {contentError}");

            // The equipment slot → equipped-container slot table (InventoryDefinition.txt) a swing reads for the held tool
            // (Durability.ToolStrength): main hand 2 at slot 2, as the tree rule tests set it. Restored on Dispose.
            previousEquipSlots = Inventory.EquipSlotToContainerSlotForTests;
            Inventory.EquipSlotToContainerSlotForTests = new Dictionary<uint, uint> { [2] = 2 };

            // A re-zone sends the landscape's changed-cell manifest (ZoneTerrain.SendManifest), which asks the
            // Environment Server: the in-process one, as other tests connect it (this landscape has no cells, so the
            // manifest is the same empty one whatever other tests stored).
            previousEnvironment = EnvironmentServer.Instance;
            if (previousEnvironment == null)
                EnvironmentServer.Connect(new LocalEnvironmentServer((z, min, max) => new()));
        }

        public void Dispose()
        {
            try
            {
                foreach (WorldSession s in players)
                    PlayerManager.PlayersForTests.Remove(s.Player);
                lock (Props.SyncForTests)
                    foreach (Props.PlacedProp p in placed)
                    {
                        Props.UnindexLockedForTests(p);
                        Props.PropsForTests.Remove(p);
                        Props.ByGuidForTests.Remove(p.Spawn.Guid);
                    }
                lock (StoryTools.KindCacheForTests)
                    foreach ((uint id, (bool had, StoryTools.Kind kind)) in replacedKinds)
                        if (had)
                            StoryTools.KindCacheForTests[id] = kind;
                        else
                            StoryTools.KindCacheForTests.Remove(id);
                Gathering.TreeHealth = previousTreeHealth;
                Chests.ChestPropsForTests = previousChests;
                StoryTools.CreaturePropsForTests = previousCreatureProps;
                Creatures.LifeRowsForTests = previousLifeRows;
                Inventory.EquipSlotToContainerSlotForTests = previousEquipSlots;
                ContentTables.CurrentForTests = previousContent;
                (ContentTables.BakedRootOverride, ContentTables.OverrideRootOverride) = (previousBakedRoot, previousOverrideRoot);
                if (previousRespawn is Gathering.RespawnModel respawn)
                    Gathering.RespawnForTests = respawn;
                if (previousEnvironment == null)
                    EnvironmentServer.InstanceForTests = null;
                UnlistGrids();
                TerrainHeights.TestGround = null;
            }
            finally
            {
                World.Dispose();
                // The players' sessions, creatures and streams leave with the next reset (FakeWorld.Reset); do it now so
                // the next test starts clean even if it does not reset.
                FakeWorld.Reset();
            }
        }

        // ------------------------------------------------------------------------------------------------ the ground

        /// <summary>
        /// Lists a tiny stand-in height grid for a landscape in TerrainHeights (its grid table,
        /// <c>TerrainHeights.GridsForTests</c>), unless one is loaded: only so <c>Has(zone)</c> is true. Heights come from
        /// <c>TestGround</c> (checked before any grid). The grid's type is a private nested class with no seam (an internal
        /// member cannot expose it), so the stand-in is made and filled by reflection on that type.
        /// </summary>
        private void ListGrid(uint zone)
        {
            Type gridType = Private.Nested(typeof(TerrainHeights), "Grid");
            IDictionary grids = TerrainHeights.GridsForTests;
            lock (TerrainHeights.SyncForTests)
            {
                if (grids.Contains(zone))
                    return;
                object grid = Activator.CreateInstance(gridType, nonPublic: true)!;
                gridType.GetField("Size")!.SetValue(grid, 2);
                gridType.GetField("Step")!.SetValue(grid, 2f);
                gridType.GetField("Unit")!.SetValue(grid, 1f);
                gridType.GetField("BaseY")!.SetValue(grid, GroundY);
                gridType.GetField("Heights")!.SetValue(grid, new ushort[4]);
                gridType.GetField("Materials")!.SetValue(grid, new ushort[4]);
                // Used now: the idle trim (Gathering.Update, once a minute) drops grids unused for 10 minutes.
                gridType.GetField("LastUsed")!.SetValue(grid, GameClock.UtcNow);
                grids[zone] = grid;
                addedGrids.Add(zone);
            }
        }

        private void UnlistGrids()
        {
            lock (TerrainHeights.SyncForTests)
                foreach (uint zone in addedGrids)
                    TerrainHeights.GridsForTests.Remove(zone);
            addedGrids.Clear();
        }

        // ------------------------------------------------------------------------------------------------ trees

        /// <summary>
        /// The tree census of the landscape, run here instead of on Gathering's census thread. On a server the first
        /// visit of a landscape queues the census (Gathering.AwaitCensus), a background thread runs it
        /// (Gathering.RunCensus: every spot the generator makes, sorted into pools) and puts the result in a queue the
        /// world tick takes in (Gathering.RespawnUpdate → Install: each pool's min / max, the first population rolled, the
        /// respawns of pools below their minimum). The thread's timing is not the test's, so the census runs here, once,
        /// before the first tick, and its result goes into the same queue: the landscape is marked as requested (no
        /// thread is started) and the first tick's gathering update installs it, as a server does once the thread is
        /// done. The trees stream from the tick after (the landscape's first population waits for its census).
        /// </summary>
        private static void RunTreeCensus()
        {
            lock (Gathering.SyncForTests)
                Gathering.CensusRequestedForTests.Add(Zone);
            Gathering.RunCensusForTests(Zone, Gathering.GeneratorForTests);
        }

        /// <summary>Switches Gathering's respawn model (setting ProceduralRespawn) for this scene; put back on Dispose.</summary>
        public void UseTreeRespawn(Gathering.RespawnModel model)
        {
            previousRespawn ??= Gathering.Respawn;
            Gathering.RespawnForTests = model;
        }

        private Gathering.RespawnModel? previousRespawn;

        /// <summary>The standing trees Gathering has generated within <paramref name="radius"/> of a point: guid, where, model.</summary>
        public static List<(ulong Guid, Vector3 At, uint Model)> TreesNear(Vector3 at, float radius)
        {
            var trees = new List<(ulong, Vector3, uint)>();
            lock (Gathering.SyncForTests)
                foreach ((ulong guid, uint zone, string type, bool standing, PlayerUpdateAddLightweightProp spawn) in Gathering.NodesForTests)
                {
                    var where = new Vector3(spawn.Position.X, spawn.Position.Y, spawn.Position.Z);
                    if (zone == Zone && type == "Tree" && standing
                        && Vector2.Distance(new Vector2(where.X, where.Z), new Vector2(at.X, at.Z)) <= radius)
                        trees.Add((guid, where, spawn.ModelId));
                }
            // By guid: the region table is a dictionary, and the result must not depend on its order.
            return trees.OrderBy(t => t.Item1).ToList();
        }

        /// <summary>Respawns queued by the min / max model (Gathering's <c>respawns</c> list).</summary>
        public static int QueuedTreeRespawns
        {
            get
            {
                lock (Gathering.SyncForTests)
                    return Gathering.QueuedRespawnsForTests;
            }
        }

        // ------------------------------------------------------------------------------------------------ the world

        /// <summary>
        /// A player in the world at <paramref name="at"/> on <see cref="Zone"/>, loading screen down, introduced to (and
        /// shown) every player already added, and sent the placed props within range: the parts of PlayerManager.Enter
        /// that need no database (Introduce, SendWorldObjects).
        /// </summary>
        public WorldSession AddPlayer(ulong guid, string name, Vector3 at)
        {
            WorldSession s = World.Session(guid, name);
            CharacterModel character = s.CharacterForTests;
            character.ZoneId = Zone;
            (character.PositionX, character.PositionY, character.PositionZ) = (at.X, at.Y, at.Z);
            s.Player.LoadingScreenDown = true;
            PlayerManager.PlayersForTests.Add(s.Player);
            foreach (WorldSession other in players)
            {
                PlayerManager.IntroduceForTests(other.Player, s.Player);
                PlayerManager.IntroduceForTests(s.Player, other.Player);
            }
            players.Add(s);
            received[s] = new List<byte[]>();
            PlayerManager.SendWorldObjectsForTests(s.Player, spire: true, reassertSpire: false);
            return s;
        }

        /// <summary>
        /// A placed prop of definition <paramref name="propId"/> at <paramref name="at"/> on <see cref="Zone"/>, listed in
        /// its stream region as Props.LoadWorld lists the saved ones (no Link kind, no chest; taken out on Dispose).
        /// </summary>
        public Props.PlacedProp PlaceProp(ulong guid, uint propId, Vector3 at)
        {
            // No Link kind for the prop (StoryTools' cache of PropDefs kinds; null = none), whatever another test cached.
            lock (StoryTools.KindCacheForTests)
            {
                if (!replacedKinds.ContainsKey(propId))
                    replacedKinds[propId] = (StoryTools.KindCacheForTests.TryGetValue(propId, out StoryTools.Kind had), had);
                StoryTools.KindCacheForTests[propId] = null;
            }
            var p = new Props.PlacedProp
            {
                PropId = propId,
                Spawn = new PlayerUpdateAddLightweightProp { Guid = guid, TransientId = (uint)guid, Position = new Vector4(at, 1f) },
                Zone = Zone,
                Placed = true
            };
            lock (Props.SyncForTests)
            {
                Props.PropsForTests.Add(p);
                Props.ByGuidForTests[guid] = p;
                Props.IndexLockedForTests(p);
            }
            placed.Add(p);
            return p;
        }

        /// <summary>A creature of the dev spawn's kind next to a player (Creatures.SpawnNear, the "spawn" command).</summary>
        public void SpawnCreature(WorldSession near, float dx, float dz, string kind = "kobold")
            => Creatures.SpawnNear(near.Player, dx, dz, kind);

        // ------------------------------------------------------------------------------------------------ input

        /// <summary>Queues a client packet for the next tick's network step (fed through the server's receive path).</summary>
        public void Client(WorldSession session, byte[] wire, Channel channel = Channel.Zone)
            => pending.Add(() => FakeWorld.Feed(session, wire, channel));

        /// <summary>
        /// Queues server work for the next tick's network step, where handlers run on the server (a game action whose
        /// client packet the test does not build, e.g. a teleport or a hit).
        /// </summary>
        public void During(Action action) => pending.Add(action);

        /// <summary>The client's movement update (type 2, position and velocity) for the next tick.</summary>
        public void Move(WorldSession session, Vector3 position, Vector3 velocity)
            => Client(session, Movement(position, velocity), Channel.PositionUpdate);

        /// <summary>A line in the timeline (compared too): what the scene does next, for the reader of the golden.</summary>
        public void Note(string text) => timeline.Append("== ").Append(text).Append('\n');

        // ------------------------------------------------------------------------------------------------ ticks

        /// <summary>
        /// One server tick, <paramref name="ms"/> after the last: the clock moves (due timers run), then every system in
        /// the server's order with this tick's queued input in the network step, and what each client got is recorded.
        /// </summary>
        public void Tick(int ms = 250)
        {
            Determinism.Inline(() =>
            {
                World.Advance(ms);
                elapsedMs += ms;
                TickCount++;
                List<Action> input = pending.ToList();
                pending.Clear();
                WorldTick.Run(() =>
                {
                    foreach (Action a in input)
                        a();
                    foreach (WorldSession s in players)
                        Record(s, FakeWorld.Drain(s));
                    MovementFanout.Flush();
                });
            });
        }

        /// <summary><paramref name="count"/> ticks of <paramref name="ms"/> each, with <paramref name="each"/> queuing that tick's input.</summary>
        public void Ticks(int count, int ms = 250, Action<int> each = null)
        {
            for (int i = 0; i < count; i++)
            {
                each?.Invoke(i);
                Tick(ms);
            }
        }

        private void Record(WorldSession s, List<byte[]> sent)
        {
            if (sent.Count == 0)
                return;
            List<byte[]> all = received[s];
            timeline.Append($"tick {TickCount} @{elapsedMs / 1000.0:0.000}s {s.Player.CharacterName}:");
            // Runs of the same opcode bytes are shown once ("#12-#20 26000E000000 x9"), so the timeline stays readable.
            int i = 0;
            while (i < sent.Count)
            {
                string head = Head(sent[i]);
                int j = i;
                while (j + 1 < sent.Count && Head(sent[j + 1]) == head)
                    j++;
                int first = all.Count + i, last = all.Count + j;
                timeline.Append(first == last ? $" #{first} {head}" : $" #{first}-#{last} {head} x{j - i + 1}");
                timeline.Append(j + 1 < sent.Count ? "," : "");
                i = j + 1;
            }
            timeline.Append('\n');
            all.AddRange(sent);
        }

        /// <summary>A packet's opcode bytes in hex (stable when an opcode's enum name changes, unlike its name).</summary>
        private static string Head(byte[] packet)
        {
            (_, int length) = ZoneOpcodeCodec.GetOpcode(packet);
            return Convert.ToHexString(packet, 0, Math.Min(packet.Length, Math.Max(length, 2)));
        }

        /// <summary>Everything a player's client was sent so far, in order (whole wire packets).</summary>
        public IReadOnlyList<byte[]> Received(WorldSession s) => received[s];

        /// <summary>The timeline so far.</summary>
        public string Timeline => timeline.ToString();

        /// <summary>What the scene recorded so far: the timeline and every player's packets (copies).</summary>
        public TickRecording Recording()
            => new(Timeline, players.Select(s => (s.Player.CharacterName, (IReadOnlyList<byte[]>)received[s].ToList())).ToList());

        /// <summary>
        /// Compares (or with GOLDEN_RECORD=1 records) the scene's goldens: <c>Ticks/&lt;scene&gt;/&lt;Player&gt;.hex</c>
        /// per player and <c>Ticks/&lt;scene&gt;/timeline.txt</c>.
        /// </summary>

        // ------------------------------------------------------------------------------------------------ wire helpers

        /// <summary>The client's PlayerUpdate ClientLoading packet {u8 value}: 1 a loading screen is up, 0 it dropped.</summary>
        public static byte[] Loading(byte value) => ZoneWire.Of<PlayerUpdateLoading>(new[] { value });

        /// <summary>The client's ClientIsReady (no body): sent at login and again at the end of every re-zone load.</summary>
        public static byte[] Ready() => ZoneWire.Of<ClientIsReady>(Array.Empty<byte>());

        /// <summary>
        /// A movement update of type 2 (position and velocity) as the client sends it on the position channel: the type
        /// byte, five header bytes, then the position (2 decimals) and the velocity (5 decimals) as the client's packed
        /// signed integers (bit 0 sign, bits 1-2 extra bytes, the magnitude above; see Protocol/Movement/MovementPacking.cs). The
        /// same encoding as Framework/DeterminismTests.
        /// </summary>
        public static byte[] Movement(Vector3 position, Vector3 velocity)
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
    }

    /// <summary>
    /// The output of a <see cref="TickScene"/>: its timeline and, per player in the order they were added, every whole
    /// wire packet that player's client was sent.
    /// </summary>
    internal sealed record TickRecording(string Timeline, IReadOnlyList<(string Player, IReadOnlyList<byte[]> Packets)> Packets)
    {
        /// <summary>
        /// Compares (or with GOLDEN_RECORD=1 records) the goldens of a scene: <c>Golden/Ticks/&lt;scene&gt;/timeline.txt</c>
        /// and one <c>Golden/Ticks/&lt;scene&gt;/&lt;Player&gt;.hex</c> per player (<see cref="Golden.MatchPackets"/>).
        /// </summary>
        public void Match(string scene, string description)
        {
            Golden.MatchText($"Ticks/{scene}/timeline", Timeline,
                $"{description} Per tick, the packets each client got: index in its .hex file, opcode bytes.");
            foreach ((string player, IReadOnlyList<byte[]> packets) in Packets)
                Golden.MatchPackets($"Ticks/{scene}/{player}", packets, $"{description} Everything {player}'s client was sent, in order.");
        }

        /// <summary>The whole recording as text (for comparing two runs).</summary>
        public string Dump()
        {
            var text = new StringBuilder(Timeline);
            foreach ((string player, IReadOnlyList<byte[]> packets) in Packets)
                for (int i = 0; i < packets.Count; i++)
                    text.Append($"{player} #{i}: {Convert.ToHexString(packets[i])}").Append('\n');
            return text.ToString();
        }
    }
}
