namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// The server closes a station window its player walked away from (Game/Production/Crafting CloseWindowsAway). A Spire's own
    /// Replicators and Repair Station are template props, not placed ones: until 2026-10-21 their position was not found
    /// and every Spire station window was closed half a second after it opened.
    /// </summary>
    public class StationWindowRuleTests
    {
        private const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
        private static ulong nextGuid = 0x7B20_0000_0000_0000;

        /// <summary>A Spire on a test landscape with one station prop at <paramref name="at"/>; returns the prop's guid.</summary>
        private static ulong SpireStation(uint zone, Vector3 at)
        {
            ulong guid = System.Threading.Interlocked.Increment(ref nextGuid);
            Type siteType = typeof(Spire).GetNestedType("Site", BindingFlags.NonPublic)!;
            object site = Activator.CreateInstance(siteType)!;
            siteType.GetField("Zone")!.SetValue(site, zone);
            siteType.GetField("Props")!.SetValue(site, new List<PlayerUpdateAddLightweightProp>
            {
                new() { Guid = guid, Position = new Vector4(at, 1f) }
            });
            var sites = (IDictionary)typeof(Spire).GetField("sites", Static)!.GetValue(null)!;
            sites[zone] = site;
            var definitions = (System.Collections.Concurrent.ConcurrentDictionary<ulong, uint>)typeof(Spire).GetField("propDefinitions", Static)!.GetValue(null)!;
            definitions[guid] = 2894;
            return guid;
        }

        private static void Tick()
        {
            typeof(Crafting).GetField("lastAwayCheck", Static)!.SetValue(null, DateTime.MinValue);
            typeof(Crafting).GetMethod("CloseWindowsAway", Static)!.Invoke(null, null);
        }

        private static bool Closed(WorldSession s)
            => FakeWorld.Outgoing(s).Any(p => p.Opcode == ZoneMessageOpcode.RecipeBase && p.Body.Length >= 9 && BitConverter.ToUInt32(p.Body, 0) == 0x24 && p.Body[8] == 0);

        private static WorldSession At(FakeWorld world, Vector3 at)
        {
            ulong guid = System.Threading.Interlocked.Increment(ref nextGuid);
            WorldSession s = world.Session(guid, "Crafter" + (guid & 0xFFFF));
            var character = s.CharacterForTests;
            character.PositionX = at.X;
            character.PositionY = at.Y;
            character.PositionZ = at.Z;
            return s;
        }

        [Fact]
        public void SpireStation_StaysOpenNearby_ClosesWhenWalkedAway()
        {
            using var world = new FakeWorld();
            ulong station = SpireStation(9901, new Vector3(100f, 50f, 100f));
            WorldSession s = At(world, new Vector3(103f, 50f, 100f));
            try
            {
                Crafting.StationOpened(s.Player, 53, station);
                Tick();
                Assert.False(Closed(s));                                       // 3 m away: open
                var character = s.CharacterForTests;
                character.PositionX = 130f;
                Tick();
                Assert.True(Closed(s));                                        // 30 m away: closed
            }
            finally
            {
                Crafting.StationClosed(s.Player);
            }
        }

        /// <summary>
        /// Crafting at a Spire station (player report 2026-10-31: the Replicator "won't take resources or give me what I
        /// crafted"): the craft start looked the station up among placed props only and refused every Spire craft as too far.
        /// It now uses the walk-away close's own station and range.
        /// </summary>
        [Fact]
        public void SpireStation_CraftsNearby_RefusesFarAway()
        {
            using var world = new FakeWorld();
            ulong station = SpireStation(9903, new Vector3(100f, 50f, 100f));
            WorldSession s = At(world, new Vector3(103f, 50f, 100f));
            try
            {
                Crafting.StationOpened(s.Player, 53, station);
                Assert.False(Crafting.StationTooFar(s.Player, station));             // 3 m away: crafts
                var character = s.CharacterForTests;
                character.PositionX = 130f;
                Assert.True(Crafting.StationTooFar(s.Player, station));              // 30 m away: too far
            }
            finally
            {
                Crafting.StationClosed(s.Player);
            }
        }

        [Fact]
        public void BigStation_OpenedFromFurtherThanEightMetres_Crafts()
        {
            using var world = new FakeWorld();
            ulong station = SpireStation(9904, new Vector3(0f, 0f, 0f));
            WorldSession s = At(world, new Vector3(10f, 0f, 0f));               // clicked 10 m from its pivot
            try
            {
                Crafting.StationOpened(s.Player, 53, station);
                Assert.False(Crafting.StationTooFar(s.Player, station));
            }
            finally
            {
                Crafting.StationClosed(s.Player);
            }
        }

        [Fact]
        public void BigStation_OpenedFromFurtherThanTheLimit_StaysOpen()
        {
            using var world = new FakeWorld();
            ulong station = SpireStation(9902, new Vector3(0f, 0f, 0f));
            WorldSession s = At(world, new Vector3(10f, 0f, 0f));               // clicked 10 m from its pivot
            try
            {
                Crafting.StationOpened(s.Player, 53, station);
                Tick();
                Assert.False(Closed(s));
            }
            finally
            {
                Crafting.StationClosed(s.Player);
            }
        }

        /// <summary>
        /// The repair window (a station whose CraftingStations.txt row has CRAFTING_STATION_TYPE_ID 6), which
        /// StationOpened looks up in the shared GameTables facade since step S10: a repair station of the table is
        /// remembered for the walk-away check, another station is not, and with no table loaded (GameTableManager not
        /// initialised, as in every test) the facade's table is null and no station counts as one, as before.
        /// </summary>
        [Fact]
        public void RepairStation_IsTheTablesType6Station()
        {
            using var world = new FakeWorld();
            WorldSession s = At(world, new Vector3(5f, 0f, 5f));
            IReadOnlyDictionary<Type, object> before = GameTables.SnapshotForTests();
            try
            {
                // No CraftingStations stand-in (whatever an earlier test left): the table GameTableManager has not loaded.
                GameTables.RestoreForTests(before.Where(t => t.Key != typeof(CraftingStationsRow)).ToDictionary(t => t.Key, t => t.Value));
                Assert.Null(GameTables.CraftingStations);
                Crafting.StationOpened(s.Player, 70, 0);
                Assert.False(Crafting.OpenRepairWindowsForTests.ContainsKey(s.Player));
                GameTables.UseForTests(new KeyedClientTable<CraftingStationsRow>(new[]
                {
                    new CraftingStationsRow { Id = 70, CraftingStationTypeId = 6 },
                    new CraftingStationsRow { Id = 71, CraftingStationTypeId = 1 },
                }));
                Crafting.StationOpened(s.Player, 71, 0);
                Assert.False(Crafting.OpenRepairWindowsForTests.ContainsKey(s.Player));
                Crafting.StationOpened(s.Player, 70, 0);
                Assert.True(Crafting.OpenRepairWindowsForTests.ContainsKey(s.Player));
            }
            finally
            {
                Crafting.StationClosed(s.Player);
                GameTables.RestoreForTests(before);
            }
        }
    }
}
