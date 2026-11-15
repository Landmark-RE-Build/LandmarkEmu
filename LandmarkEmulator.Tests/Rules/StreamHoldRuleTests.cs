namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// The loading-screen stream hold (PlayerManager "Stream hold", setting StreamHoldUntilLoaded): while a login's or a
    /// re-zone's loading screen is up, only what the arrival stands on goes out (the placed props under it, the Spire's
    /// deck); the other placed props, the Spire's stations, the warp crystals and the ticked streams (creatures, trees,
    /// chests, outposts: <see cref="Player.StreamsOnHold"/>) wait for the client's ClientLoading {0}, or for the
    /// limit. It works around the 0.695 client's 64 allocator slots on 16+ thread CPUs (docs/terrain.md "Allocator slots").
    /// </summary>
    public class StreamHoldRuleTests : IDisposable
    {
        /// <summary>A landscape id no real data uses: its Spire and crystals are set up here.</summary>
        private const uint Zone = 9301;

        private const ulong NearProp = 0x7E01, FarProp = 0x7E02, DeckProp = 0x7E10, StationProp = 0x7E11, Crystal = 0x7E20;

        private readonly FakeWorld world;
        private readonly List<WorldSession> added = new();
        private readonly List<Props.PlacedProp> placed = new();

        private static PlayerKeyed Holds => Private.Keyed(typeof(PlayerManager), "holds");
        private static object PropsSync => Private.Field(typeof(Props), "sync");

        private static IDictionary Kinds => StoryTools.KindCacheForTests;
        private readonly Dictionary<uint, uint> previousChests;
        private readonly HashSet<uint> previousCreatures;
        private readonly bool addedKind;

        public StreamHoldRuleTests()
        {
            world = new FakeWorld();
            // A prop spawn asks whether the prop is a chest, a creature prop or a Link tool, from game tables that tests
            // don't load: none of them (restored on Dispose).
            previousChests = Chests.ChestPropsForTests;
            Chests.ChestPropsForTests = previousChests ?? new Dictionary<uint, uint>();
            previousCreatures = StoryTools.CreaturePropsForTests;
            StoryTools.CreaturePropsForTests = previousCreatures ?? new HashSet<uint>();
            lock (Kinds)
                if (!Kinds.Contains(1u))
                {
                    Kinds[1u] = null;   // prop 1: no Link kind
                    addedKind = true;
                }
            Place(NearProp, new Vector3(5f, -3f, 4f));     // under the arrival (within 48 m sideways, 64 m down)
            Place(FarProp, new Vector3(220f, 0f, 30f));    // within the 400 m stream range, not under the arrival
            SetUpSpire();
            SetUpCrystal();
        }

        public void Dispose()
        {
            foreach (WorldSession s in added)
            {
                PlayerManager.PlayersForTests.Remove(s.Player);
                Holds.Remove(s);
                Props.Forget(s.Player);
            }
            lock (PropsSync)
                foreach (Props.PlacedProp p in placed)
                {
                    Private.Call(typeof(Props), "UnindexLocked", p);
                    ((IList)Private.Field(typeof(Props), "props")).Remove(p);
                    ((IDictionary)Private.Field(typeof(Props), "byGuid")).Remove(p.Spawn.Guid);
                }
            ((IDictionary)Private.Field(typeof(Spire), "sites")).Remove(Zone);
            ((IDictionary)Private.Field(typeof(WarpNetwork), "underground")).Remove(Zone);
            ((IDictionary)Private.Field(typeof(WarpNetwork), "crystals")).Remove(Zone);
            Chests.ChestPropsForTests = previousChests;
            StoryTools.CreaturePropsForTests = previousCreatures;
            if (addedKind)
                lock (Kinds)
                    Kinds.Remove(1u);
            world.Dispose();
        }

        // ---- set-up ------------------------------------------------------------------------------------------------

        private void Place(ulong guid, Vector3 at)
        {
            var p = new Props.PlacedProp
            {
                PropId = 1,
                Spawn = new PlayerUpdateAddLightweightProp { Guid = guid, TransientId = (uint)guid, Position = new Vector4(at, 1f) },
                Zone = Zone,
                Placed = true
            };
            lock (PropsSync)
            {
                ((IList)Private.Field(typeof(Props), "props")).Add(p);
                ((IDictionary)Private.Field(typeof(Props), "byGuid"))[guid] = p;
                Private.Call(typeof(Props), "IndexLocked", p);
            }
            placed.Add(p);
        }

        /// <summary>A Spire on the test landscape, 300 m away: its Hub (deck, model 596) and a station.</summary>
        private static void SetUpSpire()
        {
            Type siteType = Private.Nested(typeof(Spire), "Site");
            object site = Activator.CreateInstance(siteType)!;
            siteType.GetField("Zone")!.SetValue(site, Zone);
            siteType.GetField("Position")!.SetValue(site, new Vector3(300f, 0f, 0f));
            siteType.GetField("Props")!.SetValue(site, new List<PlayerUpdateAddLightweightProp>
            {
                new() { Guid = DeckProp, TransientId = 0x7E10, ModelId = 596, Position = new Vector4(300f, 0f, 0f, 1f) },
                new() { Guid = StationProp, TransientId = 0x7E11, ModelId = 4242, Position = new Vector4(305f, 0f, 0f, 1f) },
            });
            ((IDictionary)Private.Field(typeof(Spire), "sites"))[Zone] = site;
        }

        /// <summary>One underground warp crystal on the test landscape (its prop already built).</summary>
        private static void SetUpCrystal()
        {
            Type nodeType = Private.Nested(typeof(WarpNetwork), "Node");
            object node = Activator.CreateInstance(nodeType)!;
            nodeType.GetField("Id")!.SetValue(node, Crystal);
            var nodes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(nodeType))!;
            nodes.Add(node);
            ((IDictionary)Private.Field(typeof(WarpNetwork), "underground"))[Zone] = nodes;
            ((IDictionary)Private.Field(typeof(WarpNetwork), "crystals"))[Zone] =
                new List<PlayerUpdateAddLightweightProp> { new() { Guid = Crystal, TransientId = 0x7E20 } };
        }

        private WorldSession Player(ulong guid, string name, bool loading)
        {
            WorldSession s = world.Session(guid, name);
            var character = s.CharacterForTests;
            character.ZoneId = Zone;
            s.Player.LoadingScreenDown = !loading;
            PlayerManager.PlayersForTests.Add(s.Player);
            added.Add(s);
            return s;
        }

        /// <summary>What Enter does for the world objects of a login: the hold, then the props / Spire / crystals.</summary>
        private static void EnterWorld(WorldSession s)
        {
            object hold = Private.Call(typeof(PlayerManager), "BeginEntryHold", s, DateTime.UtcNow);
            Private.Call(typeof(PlayerManager), "SendWorldObjects", s, hold, true, false);
        }

        private static List<ulong> PropsSent(WorldSession s)
            => FakeWorld.Outgoing(s)
                .Where(p => p.Opcode == ZoneMessageOpcode.PlayerUpdateAddLightweightPropWire)
                .Select(p => BitConverter.ToUInt64(p.Body, 0))
                .ToList();

        /// <summary>The props (any order) the session was sent since the last look, each once.</summary>
        private static void AssertSent(WorldSession s, params ulong[] guids)
        {
            List<ulong> sent = PropsSent(s);
            Assert.True(sent.OrderBy(g => g).SequenceEqual(guids.OrderBy(g => g)),
                $"sent [{string.Join(", ", sent.Select(g => $"0x{g:X}"))}]");
        }

        /// <summary>The client's PlayerUpdate ClientLoading packet {u8 value} (26 00 6C 00 00 00, then the byte).</summary>
        private static byte[] Loading(byte value) => ZoneWire.Of<PlayerUpdateLoading>(new[] { value });

        private static void ShowOverdue(DateTime at) => Private.Call(typeof(PlayerManager), "ShowOverdue", at);

        // ---- rules -------------------------------------------------------------------------------------------------

        [Fact]
        public void Login_OnlyTheArrivalAndTheDeck_UntilTheScreenDrops_ThenTheRestOnce()
        {
            WorldSession s = Player(0x7E81, "Loader", loading: true);

            EnterWorld(s);

            AssertSent(s, NearProp, DeckProp);
            Assert.True(s.Player.StreamsOnHold);   // creatures, trees, chests, outposts wait (their ticks ask this)
            Assert.False(Props.StreamStarted(s.Player));

            FakeWorld.Feed(s, Loading(1));   // a screen coming up: nothing
            Assert.Empty(PropsSent(s));

            FakeWorld.Feed(s, Loading(0));

            AssertSent(s, FarProp, StationProp, Crystal);   // nothing twice
            Assert.False(s.Player.StreamsOnHold);
            Assert.True(Props.StreamStarted(s.Player));
            Assert.False(PlayerManager.IsHeld(s.Player));
        }

        [Fact]
        public void Login_NoDropReport_ReleasedAtTheLimit()
        {
            WorldSession s = Player(0x7E82, "NeverDrops", loading: true);
            EnterWorld(s);
            FakeWorld.Outgoing(s);
            DateTime now = DateTime.UtcNow;

            ShowOverdue(now + PlayerManager.StreamHoldLimit - TimeSpan.FromSeconds(2));
            Assert.Empty(PropsSent(s));
            Assert.True(s.Player.StreamsOnHold);

            ShowOverdue(now + PlayerManager.StreamHoldLimit + TimeSpan.FromSeconds(1));
            AssertSent(s, FarProp, StationProp, Crystal);
            Assert.False(s.Player.StreamsOnHold);

            FakeWorld.Feed(s, Loading(0));   // a late drop sends nothing again
            Assert.Empty(PropsSent(s));
        }

        [Fact]
        public void TheLimitSetting_IsHonoured_AndClamped()
        {
            world.Config.StreamHoldLimitSeconds = 30;
            Assert.Equal(TimeSpan.FromSeconds(30), PlayerManager.StreamHoldLimit);
            world.Config.StreamHoldLimitSeconds = 1;
            Assert.Equal(TimeSpan.FromSeconds(10), PlayerManager.StreamHoldLimit);
            world.Config.StreamHoldLimitSeconds = 100000;
            Assert.Equal(TimeSpan.FromSeconds(600), PlayerManager.StreamHoldLimit);
        }

        [Fact]
        public void SettingOff_EverythingAtZoneIn_AsBefore()
        {
            world.Config.StreamHoldUntilLoaded = false;
            WorldSession s = Player(0x7E83, "Classic", loading: true);

            EnterWorld(s);

            AssertSent(s, NearProp, FarProp, DeckProp, StationProp, Crystal);
            Assert.False(s.Player.StreamsOnHold);
            Assert.True(PlayerManager.IsHeld(s.Player));   // the introductions still wait for the drop (unchanged)
        }

        [Fact]
        public void ReZone_HeldUntilItsOwnDrop_NotTheScreenBefore()
        {
            WorldSession s = Player(0x7E84, "Traveller", loading: false);
            PlayerManager.RezoneStarted(s.Player, changedLandscape: false);
            Assert.True(s.Player.StreamsOnHold);

            FakeWorld.Feed(s, Loading(0));   // the screen before this re-zone's zone-in: ignored
            Assert.True(s.Player.StreamsOnHold);

            PlayerManager.Reintroduce(s.Player);   // the zone-in (ZoneIn.FinishZoneIn): only the arrival and the deck
            AssertSent(s, NearProp, DeckProp);
            Assert.True(s.Player.StreamsOnHold);
            Assert.Equal(Spire.SpirePart.Deck, PlayerManager.SpirePartSent(s.Player));   // FinishRezone re-asserts the deck only

            FakeWorld.Feed(s, Loading(0));
            AssertSent(s, FarProp, StationProp, Crystal);
            Assert.False(s.Player.StreamsOnHold);
            Assert.Equal(Spire.SpirePart.All, PlayerManager.SpirePartSent(s.Player));
        }

        [Fact]
        public void ReZone_TheLimitRunsFromTheZoneIn()
        {
            WorldSession s = Player(0x7E85, "SlowLoad", loading: false);
            PlayerManager.RezoneStarted(s.Player, changedLandscape: false);
            DateTime started = DateTime.UtcNow;

            ShowOverdue(started + PlayerManager.StreamHoldLimit + TimeSpan.FromSeconds(1));
            Assert.True(s.Player.StreamsOnHold);   // no zone-in yet: the client is still loading the re-zone

            PlayerManager.Reintroduce(s.Player);
            FakeWorld.Outgoing(s);
            DateTime zoneIn = DateTime.UtcNow;
            ShowOverdue(zoneIn + PlayerManager.StreamHoldLimit - TimeSpan.FromSeconds(2));
            Assert.True(s.Player.StreamsOnHold);

            ShowOverdue(zoneIn + PlayerManager.StreamHoldLimit + TimeSpan.FromSeconds(1));
            Assert.False(s.Player.StreamsOnHold);
            AssertSent(s, FarProp, StationProp, Crystal);
        }

        [Fact]
        public void ReZone_NeverZonedIn_ReleasedWithTheReZoneLimit()
        {
            WorldSession s = Player(0x7E86, "Lost", loading: false);
            PlayerManager.RezoneStarted(s.Player, changedLandscape: false);

            ShowOverdue(DateTime.UtcNow + PlayerManager.RezoneHoldLimit + TimeSpan.FromSeconds(1));

            Assert.False(s.Player.StreamsOnHold);
            Assert.False(PlayerManager.IsHeld(s.Player));
            Assert.Empty(PropsSent(s));   // nothing was owed: its Reintroduce, when it comes, sends everything
        }

        [Fact]
        public void AReZoneDuringTheLoginHold_WaitsForTheReZonesDrop()
        {
            WorldSession s = Player(0x7E87, "MovedAtLogin", loading: true);
            EnterWorld(s);
            FakeWorld.Outgoing(s);

            PlayerManager.RezoneStarted(s.Player, changedLandscape: false);   // e.g. put on a Starting Location at zone-in
            s.Player.RezoneInFlight = true;
            FakeWorld.Feed(s, Loading(0));   // the login screen's drop: belongs to the screen before
            Assert.True(s.Player.StreamsOnHold);
            Assert.Empty(PropsSent(s));

            Props.Forget(s.Player);   // the re-zone's ClientIsReady: its client has no prop any more
            PlayerManager.Reintroduce(s.Player);
            s.Player.RezoneInFlight = false;   // Teleport.FinishRezone
            AssertSent(s, NearProp, DeckProp);

            FakeWorld.Feed(s, Loading(0));
            AssertSent(s, FarProp, StationProp, Crystal);
            Assert.False(s.Player.StreamsOnHold);
        }

        [Fact]
        public void ALimitDuringAReZoneInFlight_SendsNothingToTheLoadingClient()
        {
            WorldSession s = Player(0x7E88, "Busy", loading: true);
            EnterWorld(s);
            FakeWorld.Outgoing(s);
            s.Player.RezoneInFlight = true;   // a re-zone went out without RezoneStarted (not in the world list then)

            ShowOverdue(DateTime.UtcNow + PlayerManager.StreamHoldLimit + TimeSpan.FromSeconds(1));

            Assert.False(s.Player.LoadingHoldsStreams);
            Assert.Empty(PropsSent(s));   // its Reintroduce sends them
        }

        [Fact]
        public void LeavingDuringTheHold_EndsIt()
        {
            WorldSession s = Player(0x7E89, "Gone", loading: true);
            EnterWorld(s);
            PlayerManager.PlayersForTests.Remove(s.Player);   // PruneDead → Leave (dead-client timeout), or a logout

            ShowOverdue(DateTime.UtcNow);

            Assert.False(PlayerManager.IsHeld(s.Player));
            Assert.False(s.Player.LoadingHoldsStreams);
        }

        [Fact]
        public void ArrivingOnTheSpire_GetsAllItsPropsEarly()
        {
            // Covers() needs a templated Spire (a corner): emulate one by asking for the whole Spire as Enter would there.
            WorldSession s = Player(0x7E8A, "OnDeck", loading: true);
            Spire.Enter(s.Player, Spire.SpirePart.All);
            AssertSent(s, DeckProp, StationProp);
            Spire.Enter(s.Player, Spire.SpirePart.Deck);
            AssertSent(s, DeckProp);
            Spire.Enter(s.Player, Spire.SpirePart.Rest);
            AssertSent(s, StationProp);
        }
    }
}
