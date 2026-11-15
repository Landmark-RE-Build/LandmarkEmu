
namespace LandmarkEmulator.Tests.Support
{
    /// <summary>A client connection that keeps what it was sent.</summary>
    public sealed class FakeLink : IClientLink
    {
        public ulong ConnectionId { get; init; } = 1;
        public bool CanSend => true;
        public bool Closed { get; private set; }
        public List<byte[]> Sent { get; } = new();
        public void Send(byte[] packet) => Sent.Add(packet);
        public void Close() => Closed = true;
    }

    /// <summary>
    /// In-memory world state for rule tests: a world configuration (restored on Dispose), sessions with an inventory (no
    /// database: the inventory's saves fail quietly in the background), item definitions, and the packets a session queued.
    /// Everything is set through the same private state the server uses, so no game code changes behaviour for tests: the
    /// internal test seams (<c>*ForTests</c> accessors, LandmarkEmulator.WorldServer's <c>*.TestSeams.cs</c> files) name it
    /// at compile time instead of by reflection.
    ///
    /// <para><b>A clean start.</b> Construction runs <see cref="Reset"/>: the game's run-time statics (per session, per
    /// character, per entity), its timers and its id counters go back to their start-up values, whatever earlier tests
    /// left there. With <c>deterministic: true</c> the world also runs on a <see cref="ManualClock"/> and a seeded
    /// <see cref="GameRandom"/>, so the same test produces the same bytes on every run and in any test order: what a
    /// golden needs (docs/refactor-plan.md, step 1a-det).</para>
    /// </summary>
    public sealed class FakeWorld : IDisposable
    {
        /// <summary>The seed of <see cref="GameRandom"/> in deterministic mode.</summary>
        public const int DefaultSeed = 0x4C4D;   // "LM"

        private readonly WorldServerConfiguration previous;
        private readonly bool deterministic;
        private readonly Dictionary<uint, ItemDefinitionManager.ItemDefinition> previousDefinitions;

        public WorldServerConfiguration Config { get; }

        /// <summary>A database that is never reached: its context fails at once (no connection string), inside Save's catch.</summary>
        private sealed class NoDatabase : LandmarkEmulator.Database.Configuration.IDatabaseConfig
        {
            public LandmarkEmulator.Database.Configuration.IConnectionString GetConnectionString(LandmarkEmulator.Database.Configuration.DatabaseType type) => null;
        }

        static FakeWorld()
        {
            // The message table (EnqueueMessage looks a model's opcode up in it); built once per process.
            EnsureMessageTable();
            var db = LandmarkEmulator.Shared.Database.DatabaseManager.Instance;
            if (db.CharacterDatabase == null)
                SetProperty(db, "CharacterDatabase", new LandmarkEmulator.Database.Character.CharacterDatabase(new NoDatabase()));
            // The world data the same way (Db.World: its saves fail inside Save's catch too).
            if (Db.WorldForTests == null)
                Db.WorldForTests = new WorldDatabase(new NoDatabase());
            // Item guids continue from the database's highest; start them here instead.
            if (Inventory.NextItemGuidForTests == 0)
                Inventory.NextItemGuidForTests = FirstItemGuid;
            // Game-table lookups an inventory makes, empty: no resource-bag items, no cost multipliers, no tool stats.
            Inventory.ResourceSlotsForTests ??= new Dictionary<uint, (uint Slot, uint Max)>();
            Inventory.CostMultipliersForTests ??= new Dictionary<uint, float>();
            Inventory.SendItemStats = false;
        }

        /// <summary>Builds the zone message table unless it is built (a second Initialise throws on its duplicate keys).</summary>
        public static void EnsureMessageTable()
        {
            lock (typeof(ZoneMessageManager))
                if (ZoneMessageManager.Instance.ServerMessageOpcodesForTests == null)
                    ZoneMessageManager.Instance.Initialise();
        }

        /// <param name="configure">Changes to a default world configuration (restored on Dispose).</param>
        /// <param name="deterministic">Run on a manual clock and a seeded random source (see <see cref="Reset"/>);
        /// both are put back to the system ones on Dispose.</param>
        public FakeWorld(Action<WorldServerConfiguration> configure = null, bool deterministic = false)
        {
            this.deterministic = deterministic;
            Reset(deterministic);
            previous = WorldConfig.Current;
            Config = new WorldServerConfiguration();
            configure?.Invoke(Config);
            SetConfig(Config);
            previousDefinitions = ItemDefinitionManager.DefinitionsForTests;
            ItemDefinitionManager.DefinitionsForTests = new Dictionary<uint, ItemDefinitionManager.ItemDefinition>(previousDefinitions);
            // Always the default slots: a test that changes them (WeaponInputRuleTests) does not have to put them back, and
            // the next test is not left with its slots (setting them only when unset made the order matter).
            EquipSlots((2, 2), (4, 7), (5, 8), (8, 3));
        }

        /// <summary>
        /// Puts the world back to a clean start (docs/refactor-plan.md, step 1a-det). In this order:
        /// <list type="number">
        ///   <item>the clock and the random numbers: deterministic = a new <see cref="ManualClock"/> (fixed start,
        ///     moves only with <see cref="Advance(int)"/>) and <see cref="GameRandom"/> seeded with
        ///     <see cref="DefaultSeed"/>; otherwise the system clock and <see cref="Random.Shared"/>, as in
        ///     production;</item>
        ///   <item>every module's run-time statics (<see cref="WorldReset.ResetAll"/>: sessions, players, props,
        ///     creatures, timers, id counters ...), after the clock, so timers that start "now" start from it;</item>
        ///   <item>the item guid counters (the inventory's, and the one <see cref="Item"/> uses).</item>
        /// </list>
        /// Not reset: tables (item definitions, the message table, game-table seams a test set), settings, and the
        /// world-preparation and terrain data docs/refactor-plan.md lists. A test that sets such a table restores it.
        /// </summary>
        public static void Reset(bool deterministic = false)
        {
            if (deterministic)
            {
                Determinism.UseManualClock();
                Determinism.Seed(DefaultSeed);
            }
            else
            {
                Determinism.UseSystemClock();
                Determinism.Unseed();
            }
            WorldReset.ResetAll();
            Inventory.NextItemGuidForTests = FirstItemGuid;
            nextItem = FirstTestItem;
        }

        /// <summary>The manual clock of a deterministic world (null otherwise).</summary>
        internal ManualClock Clock => deterministic ? Determinism.Clock : null;

        /// <summary>
        /// Moves a deterministic world's clock forward (<see cref="ManualClock.Advance(TimeSpan)"/>): timers that fall
        /// due run, in due order. Fails in a world on the system clock.
        /// </summary>
        public void Advance(int milliseconds)
            => (Clock ?? throw new InvalidOperationException("Advance needs a deterministic FakeWorld.")).Advance(milliseconds);

        public static void SetConfig(WorldServerConfiguration config)
            => typeof(ConfigurationManager<WorldServerConfiguration>).GetProperty("Config")!
                .GetSetMethod(true)!.Invoke(ConfigurationManager<WorldServerConfiguration>.Instance, new object[] { config });

        /// <summary>
        /// The equipped container's (equipment slot, slot number) pairs, as InventoryDefinition.txt would give them (the
        /// game tables are not loaded in tests): main hand 2 at 2, feet 4 at 7, grappling hook 5 at 8, chest 8 at 3.
        /// </summary>
        public static void EquipSlots(params (uint EquipSlotId, uint SlotNumber)[] slots)
            => Inventory.EquippedSlotsForTests = slots.ToHashSet();

        public void Define(ItemDefinitionManager.ItemDefinition definition)
            => ItemDefinitionManager.DefinitionsForTests[definition.Id] = definition;

        /// <summary>The first guid the inventory hands out in tests (on a server it continues from the database's highest).</summary>
        private const ulong FirstItemGuid = 0x6000_0000ul;

        /// <summary>Guids of the items <see cref="Item"/> makes count up from here.</summary>
        private const ulong FirstTestItem = 0x5000_0000;

        private static ulong nextItem = FirstTestItem;

        public static CharacterItemModel Item(uint definition, uint count = 1, uint container = Inventory.BagContainer, uint slot = 0,
            float wear = 0f, DateTime? tradeableAfter = null)
            => new() { Id = ++nextItem, ItemDefinitionId = definition, Count = count, Container = container, Slot = slot, Wear = wear,
                TradeableAfter = tradeableAfter };

        /// <summary>
        /// A logged-in player's connection with these items (at least one, or the inventory would hand out the starter kit):
        /// the session, for what is fed to it and drained from it (<see cref="Feed(WorldSession, byte[], Channel)"/>,
        /// <see cref="Drain"/>, <see cref="Outgoing"/>); the game systems take its <see cref="WorldSession.Player"/>.
        /// </summary>
        public WorldSession Session(ulong guid, string name, params CharacterItemModel[] items) => Session(guid, name, null, items);

        /// <summary>
        /// As <see cref="Session(ulong, string, CharacterItemModel[])"/>, as the player (rewrite step P6: Player and
        /// WorldSession no longer convert to each other; <see cref="Player.Session"/> is its connection).
        /// </summary>
        public Player Player(ulong guid, string name, params CharacterItemModel[] items) => Session(guid, name, null, items).Player;

        /// <summary>As <see cref="Session(ulong, string, CharacterItemModel[])"/>, signed in with this account (membership).</summary>
        public WorldSession Session(ulong guid, string name, LandmarkEmulator.Database.Auth.Model.AccountModel account,
            params CharacterItemModel[] items)
        {
            var session = new WorldSession(new FakeLink(), account, "0.695.0", ClientProtocol.LandmarkClientProtocol_709, "");
            foreach (CharacterItemModel item in items)
                item.CharacterId = guid;
            var character = new CharacterModel { Id = guid, Name = name, Items = items.Length > 0 ? items.ToList()
                : new List<CharacterItemModel> { Item(3253) } };
            session.CharacterForTests = character;
            session.SetPlayerGuidForTests(guid);
            session.SetInventoryForTests(new Inventory(character));
            return session;
        }

        public static void SetProperty(object target, string name, object value)
            => target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
                .GetSetMethod(true)!.Invoke(target, new[] { value });

        // ------------------------------------------------------------------------------------------------ the wire
        // Client input goes in through the same entry the gateway uses, and output is taken either from the session's
        // queue (Outgoing: opcode + body, before Flush) or from the link after a Flush (Drain: whole wire packets, as
        // the client would receive them). See ZoneWire for why tests feed bytes rather than call handler methods.

        /// <summary>
        /// Runs one client packet through the server's real receive path: <see cref="WorldSession.FromClient"/>, the
        /// entry the gateway calls for every tunnelled client packet (ClientSession / GatewayLink). On the zone channel
        /// that is the WorldEditing fast path, <c>OpcodeStats</c>, the opcode codec, telemetry, the model read and the
        /// handler dispatch with the server's exception policy (MessageHandlers.Run: an exception is logged and the
        /// packet is over; an InvalidPacketValueException also disconnects); on <see cref="Channel.PositionUpdate"/>
        /// it is the movement path. Nothing is taken out of the session's queue: assert with <see cref="Outgoing"/> or
        /// <see cref="Drain"/> afterwards. A session whose link is closed drops the packet, as the server does.
        ///
        /// <para>Because the server swallows what goes wrong (it must: one bad packet may not stop the tick), a test
        /// would not notice a packet that was dropped or a handler that threw, and could pass for the wrong reason.
        /// So <c>Feed</c> fails the test when the packet is not one the server would hand to a handler (unknown
        /// opcode, no model, a body the model cannot read, no handler; checked up front on a separate copy of the
        /// model) or when the dispatcher logged an error on this thread while it ran (a handler exception: see
        /// <see cref="DispatchLogger"/>). Use <see cref="FeedUnchecked"/> to send such packets on purpose.</para>
        /// </summary>
        /// <param name="session">The receiving session (from <see cref="Session(ulong, string, CharacterItemModel[])"/>).</param>
        /// <param name="wire">The whole packet as the client sends it: opcode bytes + body (<see cref="ZoneWire.Of"/>).</param>
        /// <param name="channel">The tunnel channel; zone packets by default.</param>
        public static void Feed(WorldSession session, byte[] wire, Channel channel = Channel.Zone)
        {
            if (channel == Channel.Zone)
                AssertHandled(session, wire);
            List<string> errors = FeedErrorWatch.During(DispatchLogger, () => session.FromClient(channel, wire));
            if (errors.Count > 0)
                Assert.Fail($"Feeding {Wire.Show(wire.Take(8).ToArray())}{(wire.Length > 8 ? " ..." : "")} logged "
                    + $"{errors.Count} error(s):\n  " + string.Join("\n  ", errors));
        }

        /// <summary>
        /// The logger the receive path hands to <c>MessageHandlers.Run</c>, which logs a handler's exception at Error
        /// level: WorldSession's own (NLog's GetCurrentClassLogger). When the rework moves dispatch to another class
        /// (docs/refactor-plan.md), point this at that class; the self-test
        /// <c>FakeWorldWireTests.Feed_FailsWhenTheHandlerThrows</c> fails until it is right.
        /// </summary>
        public static readonly string DispatchLogger = typeof(WorldSession).FullName;

        /// <summary>As <see cref="Feed(WorldSession, byte[], Channel)"/> without its checks: for packets a test sends
        /// knowing the server drops them or a handler fails on them (malformed bodies, unknown opcodes).</summary>
        public static void FeedUnchecked(WorldSession session, byte[] wire, Channel channel = Channel.Zone)
            => session.FromClient(channel, wire);

        /// <summary>
        /// Fails unless the server would hand this zone packet to a handler: the WorldEditing fast path and telemetry
        /// need none; a packet the zone dispatcher takes (a new-form model, or a family's fallback; rewrite step W0.7) needs
        /// a body its model reads and a handler; anything else needs a known opcode, a model for it, a body that model
        /// reads without throwing (trailing bytes are allowed: the server only warns about them) and a registered handler.
        /// </summary>
        private static void AssertHandled(WorldSession session, byte[] wire)
        {
            if (wire.Length >= 2 && wire[0] == 0x0C && wire[1] == 0x01)
                return;
            string shown = Wire.Show(wire.Take(8).ToArray());
            ZoneDispatch<WorldSession> taken = ZoneMessageManager.Instance.Dispatcher.Decode(session, wire, Direction.ToServer);
            switch (taken.Outcome)
            {
                case ZoneDispatchOutcome.Message:
                case ZoneDispatchOutcome.Fallback:
                    return;
                case ZoneDispatchOutcome.Unreadable:
                    throw new XunitException($"Feed: {taken.Message.GetType().Name} cannot read the body of {shown} "
                        + $"({taken.Error.Message}); the server would drop it.");
                case ZoneDispatchOutcome.NoHandler:
                    throw new XunitException($"Feed: {taken.Message.GetType().Name} has no handler; the server would drop it.");
                case ZoneDispatchOutcome.ShortHeader:
                    throw new XunitException($"Feed: {shown} is shorter than its family's header; the server would drop it.");
            }
            (ZoneMessageOpcode? opcode, int length) = ZoneOpcodeCodec.GetOpcode(wire);
            if (opcode is not ZoneMessageOpcode known)
                throw new XunitException($"Feed: {shown} has no known opcode; the server would drop it.");
            if (Telemetry.IsTelemetry(known))
                return;
            IReadable model = ZoneMessageManager.Instance.GetZoneMessage(known, session.ClientProtocol)
                ?? throw new XunitException($"Feed: {known} has no client model; the server would drop it.");
            try
            {
                model.Read(new GamePacketReader(wire[length..]));
            }
            catch (Exception e)
            {
                throw new XunitException($"Feed: {model.GetType().Name} cannot read the body of {shown} ({e.Message}); "
                    + "the server would drop it.");
            }
            if (ZoneMessageManager.Instance.GetZoneMessageHandler(known, session.ClientProtocol) == null)
                throw new XunitException($"Feed: {known} has no handler; the server would drop it.");
        }

        /// <summary>As <see cref="Feed(WorldSession, byte[], Channel)"/>, from hex ("26 00 6C 00 00 00 00"; spaces ignored).</summary>
        public static void Feed(WorldSession session, string hex, Channel channel = Channel.Zone)
            => Feed(session, Wire.Hex(hex), channel);

        /// <summary>
        /// Feeds one zone packet (<see cref="Feed(WorldSession, byte[], Channel)"/>) and returns what the session queued
        /// in answer, taken out of its queue (<see cref="Outgoing"/>). Anything already queued before the call is
        /// included, so take it out first when it does not belong to the answer.
        /// </summary>
        public static List<(ZoneMessageOpcode Opcode, byte[] Body)> Receive(WorldSession session, byte[] wire)
        {
            Feed(session, wire);
            return Outgoing(session);
        }

        /// <summary>
        /// Runs the session's tick send (<see cref="WorldSession.Flush"/>: queued events, raw developer packets, the
        /// pending movement of other players, then the packet queue, each written with its wire opcode) and returns
        /// every packet the link was given, in order, clearing the link's list. Each entry is a whole wire packet
        /// (opcode bytes + body), the form packet goldens (<see cref="Golden.MatchPackets"/>) record, so they also
        /// catch a wrong opcode header width.
        /// </summary>
        public static List<byte[]> Drain(WorldSession session)
        {
            session.Flush();
            var link = (FakeLink)session.Link;
            List<byte[]> sent = link.Sent.ToList();
            link.Sent.Clear();
            return sent;
        }

        /// <summary>
        /// The packets queued for a session (opcode and body), taken out of its queue. A packet of a family that moved to
        /// its models (a new-form header, rewrite step W0.7) is shown the way the legacy send queued it: its legacy opcode
        /// (<see cref="ZonePacket.Opcode"/>) and everything after that opcode's bytes (the sub, then the body), so a test
        /// reads it the same before and after its family moves.
        /// </summary>
        public static List<(ZoneMessageOpcode Opcode, byte[] Body)> Outgoing(WorldSession session)
        {
            ConcurrentQueue<ZonePacket> queue = session.OutgoingPacketsForTests;
            var list = new List<(ZoneMessageOpcode, byte[])>();
            while (queue.TryDequeue(out ZonePacket packet))
                list.Add((packet.Opcode, LegacyBody(packet)));
            return list;
        }

        private static byte[] LegacyBody(ZonePacket packet)
        {
            if (packet.Header == null)
                return packet.Data;
            int opcodeBytes = packet.Opcode == default ? 0 : ZoneOpcodeCodec.GetOpcodeBytes(packet.Opcode).Length;
            return packet.Header[Math.Min(opcodeBytes, packet.Header.Length)..].Concat(packet.Data).ToArray();
        }

        public void Dispose()
        {
            SetConfig(previous);
            ItemDefinitionManager.DefinitionsForTests = previousDefinitions;
            if (deterministic)
            {
                Determinism.UseSystemClock();
                Determinism.Unseed();
            }
        }
    }

    /// <summary>
    /// Calls private static members of the server (pure helpers that have no public entry point) and reaches its private
    /// state by reflection.
    ///
    /// <para><b>Sweep-proof</b> (docs/refactor-plan.md, "The Player entity"): the Player sweep retypes private fields,
    /// collections and parameters from <see cref="WorldSession"/> to <see cref="Player"/>, one module at a time, so a test
    /// that reaches them by name must work with either type. A lookup with the wrong one fails only when the test runs, and
    /// a non-generic one (<see cref="IDictionary.Contains"/>, <see cref="IDictionary.Remove"/>) even fails silently. So:
    /// <c>Call</c> converts a session argument to its Player (and back) when the method takes the other one, and the
    /// result of <c>Call&lt;T&gt;</c>; <see cref="Keyed"/> reaches a session- or Player-keyed private dictionary or set
    /// with every key converted to the collection's own key type; <see cref="As"/> converts one value for a
    /// reflection setter (<c>field.SetValue(x, Private.As(field.FieldType, session))</c>). The players list is
    /// <c>PlayerManager.PlayersForTests</c>. Architecture/TestSeamTests checks that no test reaches a session- or
    /// Player-typed static member by plain reflection.</para>
    /// </summary>
    public static class Private
    {
        public static object Call(Type type, string method, params object[] args)
        {
            MethodInfo[] named = type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(x => x.Name == method && x.GetParameters().Length == args.Length).ToArray();
            // The exact match first, as before the sweep (a twin pair takes both types); then one through the conversion.
            MethodInfo m = named.FirstOrDefault(x => Fits(x, args, convert: false))
                ?? named.FirstOrDefault(x => Fits(x, args, convert: true))
                ?? throw new MissingMethodException(type.Name, method);
            ParameterInfo[] parameters = m.GetParameters();
            for (int i = 0; i < args.Length; i++)
                if (!parameters[i].ParameterType.IsByRef)
                    args[i] = As(parameters[i].ParameterType, args[i]);
            try
            {
                return m.Invoke(null, args);
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }

        public static T Call<T>(Type type, string method, params object[] args) => (T)As(typeof(T), Call(type, method, args));

        private static bool Fits(MethodInfo method, object[] args, bool convert)
            => method.GetParameters().Zip(args).All(p => p.Second == null || p.First.ParameterType.IsByRef
                || p.First.ParameterType.IsInstanceOfType(convert ? As(p.First.ParameterType, p.Second) : p.Second));

        /// <summary>
        /// <paramref name="value"/> as <paramref name="type"/> takes it: a session becomes its Player, or a Player its
        /// session, when the type takes only the other one; anything else is returned unchanged.
        /// </summary>
        public static object As(Type type, object value)
        {
            if (value == null || type.IsInstanceOfType(value))
                return value;
            if (value is WorldSession session && type.IsAssignableFrom(typeof(Player)))
                return session.Player;
            if (value is Player player && type.IsAssignableFrom(typeof(WorldSession)))
                return player.Session;
            return value;
        }

        public static object Field(Type type, string name)
            => type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(null);

        /// <summary>The private static dictionary or set <paramref name="name"/>, keyed by sessions or Players (<see cref="PlayerKeyed"/>).</summary>
        public static PlayerKeyed Keyed(Type type, string name) => new(Field(type, name));

        public static Type Nested(Type type, string name) => type.GetNestedType(name, BindingFlags.NonPublic | BindingFlags.Public)!;
    }

    /// <summary>
    /// A private dictionary or set of the server keyed by <see cref="WorldSession"/> or by <see cref="Player"/> (the Player
    /// sweep changes which, see <see cref="Private"/>): every key is converted to the collection's own key type first, so a
    /// probe never misses because the test holds the other type. <see cref="Lock"/> is the collection itself, which the
    /// server locks.
    /// </summary>
    public sealed class PlayerKeyed
    {
        private readonly object collection;
        private readonly Type keyType;

        public PlayerKeyed(object collection)
        {
            this.collection = collection ?? throw new ArgumentNullException(nameof(collection));
            Type type = collection.GetType();
            keyType = type.IsGenericType ? type.GetGenericArguments()[0] : null;
            if (keyType != typeof(WorldSession) && keyType != typeof(Player))
                throw new ArgumentException($"{type} is not keyed by WorldSession or Player", nameof(collection));
        }

        /// <summary>The collection itself (the object the server locks around it).</summary>
        public object Lock => collection;

        /// <summary>A dictionary's value for the key (null when it has none); setting it adds or replaces the entry.</summary>
        public object this[object key]
        {
            get => Dictionary[Key(key)];
            set => Dictionary[Key(key)] = value;
        }

        public bool Contains(object key) => collection is IDictionary map ? map.Contains(Key(key)) : (bool)Set("Contains", key);

        /// <summary>Adds the key to a set (a dictionary takes its entries through the indexer).</summary>
        public bool Add(object key) => (bool)Set("Add", key);

        public void Remove(object key)
        {
            if (collection is IDictionary map)
                map.Remove(Key(key));
            else
                Set("Remove", key);
        }

        private IDictionary Dictionary
            => collection as IDictionary ?? throw new InvalidOperationException($"{collection.GetType()} is not a dictionary");

        private object Key(object key) => Private.As(keyType, key);

        private object Set(string method, object key)
            => collection.GetType().GetMethod(method, new[] { keyType })!.Invoke(collection, new[] { Key(key) });
    }
}
