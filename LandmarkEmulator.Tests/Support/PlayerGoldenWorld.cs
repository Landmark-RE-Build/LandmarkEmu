using System.Runtime.CompilerServices;
using LandmarkEmulator.Database.Auth.Model;

namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// The world the player goldens run in (Rules/Player*GoldenTests.cs, docs/refactor-plan.md: the safety net for moving
    /// the player's state out of <see cref="WorldSession"/>): a deterministic <see cref="FakeWorld"/> plus everything the
    /// login and the per-player packet builders read that FakeWorld leaves out, each set to a small fixture and put back
    /// on <see cref="Dispose"/>:
    /// <list type="bullet">
    ///   <item>an empty character / auth database (<see cref="PlayerGoldenDatabase"/>), so the synchronous reads of the
    ///     login find nothing instead of throwing;</item>
    ///   <item>the game tables the login reads (<see cref="GameTableManager"/>: two profiles, two default action slots,
    ///     empty recipe tables), built in memory;</item>
    ///   <item>the shared settings with <c>GameDataPath</c> on an empty folder (the <c>gameData/*.txt</c> tables are
    ///     not part of the repository: each feature that reads one falls back to its built-in default, as on a server
    ///     without them);</item>
    ///   <item>a fresh in-process terrain service (<see cref="LocalEnvironmentServer"/>);</item>
    ///   <item>the fixture items (<see cref="DefineItems"/>);</item>
    ///   <item>the lazily built caches the login fills (store catalogue, guild list, Spire sites ...; <see cref="Caches"/>):
    ///     emptied before, so a golden never depends on what an earlier test left in them, and their old contents put
    ///     back after, so no other test sees this world's.</item>
    /// </list>
    ///
    /// <para>The fixture characters (<see cref="Alpha"/>, <see cref="Bravo"/>, <see cref="Charlie"/>) differ in race,
    /// gender, profile, appearance, equipment, coins, saved position and account (member, admin), so the goldens cover
    /// the optional parts of each body (customisations, off-hand model, ambient effect, membership flag ...).</para>
    /// </summary>
    public sealed class PlayerGoldenWorld : IDisposable
    {
        public FakeWorld World { get; }

        private readonly List<Action> undo = new();
        private readonly IDisposable database;
        private bool disposed;

        /// <param name="configure">Changes to the world configuration (restored on Dispose, as FakeWorld's).</param>
        public PlayerGoldenWorld(Action<WorldServerConfiguration> configure = null)
        {
            // Caches first, so the world's reset and everything after start from empty ones.
            foreach ((string _, Func<Action> empty) in Caches)
                undo.Add(empty());
            undo.Add(UseTables());
            undo.Add(UseGameDataFolder());
            undo.Add(UseTerrain());
            World = new FakeWorld(config =>
            {
                // Charlie is an admin (SendSelf's admin flag, Admin.Enter): by character name, as a server owner lists it.
                config.Admins = new List<string> { "character:" + Charlie.Name };
                configure?.Invoke(config);
            }, deterministic: true);
            database = PlayerGoldenDatabase.Use();
            DefineItems();
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            World.Dispose();
            database.Dispose();
            // The players and timers of this world go now, not when the next FakeWorld starts (system clock again).
            FakeWorld.Reset();
            for (int i = undo.Count - 1; i >= 0; i--)
                undo[i]();
        }

        /// <summary>
        /// Lazily built static caches the login and the builders fill from tables, settings or the database: emptied for
        /// the golden and restored after (<see cref="StaticState"/>), each through its internal <c>*ForTests</c> seam
        /// (a field that is replaced is set to null, a read-only table is cleared and refilled). Found by comparing every
        /// static field of the game assemblies before and after a login burst; a cache that is added later and changes a
        /// golden with the test order belongs here. The name is the field the seam wraps, for messages.
        /// </summary>
        internal static readonly (string Name, Func<Action> Empty)[] Caches =
        {
            ("CharacterStats.remote", () => StaticState.Empty(() => CharacterStats.RemoteForTests, v => CharacterStats.RemoteForTests = v)),
            ("Templates.starterModels", () => StaticState.EmptyTable(Templates.StarterModelsForTests)),
            ("Store.catalogue", () => StaticState.Empty(() => Store.CatalogueForTests, v => Store.CatalogueForTests = v)),
            ("Store.everything", () => StaticState.Empty(() => Store.EverythingForTests, v => Store.EverythingForTests = v)),
            ("RecipeBook.recipesByItem", () => StaticState.Empty(() => RecipeBook.RecipesByItemForTests, v => RecipeBook.RecipesByItemForTests = v)),
            ("RecipeBook.unlockRecipes", () => StaticState.Empty(() => RecipeBook.UnlockRecipesForTests, v => RecipeBook.UnlockRecipesForTests = v)),
            ("Guilds.guilds", () => StaticState.Empty(() => Guilds.GuildsForTests, v => Guilds.GuildsForTests = v)),
            ("Spire.sites", () => StaticState.EmptyTable(Spire.SitesForTests)),
            ("SiteUpkeep.zoneName", () => StaticState.Empty(() => SiteUpkeep.ZoneNameForTests, v => SiteUpkeep.ZoneNameForTests = v)),
            ("WeaponAttacks.modelClasses", () => StaticState.Empty(() => WeaponAttacks.ModelClassesForTests, v => WeaponAttacks.ModelClassesForTests = v)),
            // The terrain service's per-landscape data (filled for the fixtures' landscape on first use): emptied, so a
            // terrain edit or vein another test made there cannot reach a golden's manifest.
            ("LandscapeContinents.tables", () => StaticState.EmptyTable(LandscapeContinents.TablesForTests)),
            ("LandscapeContinents.newbie", () => StaticState.EmptyTable(LandscapeContinents.NewbieForTests)),
            ("OreVeins.zones", () => StaticState.EmptyTable(OreVeins.ZonesForTests)),
            ("TerrainEdits.stores", () => StaticState.EmptyTable(TerrainEdits.StoresForTests)),
            ("TerrainMaterials.maps", () => StaticState.EmptyTable(TerrainMaterials.MapsForTests)),
            // The terrain heights probed per landscape: the login looks up the fixtures' landscape, whose grid the tests
            // do not ship, and TerrainHeights then lists it as missing for the rest of the process. Emptied and put back,
            // so a later test (the sub-sweep's safe-teleport rows) sees the landscape as never probed, whatever the order.
            ("TerrainHeights.grids", () => StaticState.EmptyTable(TerrainHeights.GridsForTests)),
            ("TerrainHeights.missing", () => StaticState.EmptyCollection(TerrainHeights.MissingForTests)),
        };

        // ------------------------------------------------------------------------------------------------ fixtures

        /// <summary>One fixture character: what the gateway's character row and the account hold at login.</summary>
        public sealed record Fixture(ulong Guid, string Name, byte Race, byte Gender, uint Profile, uint SkinTint,
            (uint Slot, uint Option, uint Tint)[] Look, string Bio, Vector3 Position, Quaternion Rotation, uint LoginCount,
            uint PlayedMinutes, DateTime Created, uint Coins, (uint Definition, uint Container, uint Slot)[] Items,
            byte MemberType, (uint Foreground, uint Background, uint Size)? Bubble = null);

        /// <summary>The landscape every fixture is on (the default world's 406, whose zone details are the capture).</summary>
        public const uint Zone = 406;

        // Fixture item definitions (ids far from the client's).
        public const uint ChestArmour = 990401, Boots = 990402, SwordAndShield = 990403, GlowingStaff = 990404,
            GrapplingHook = 990405, Pick = 990406, Stone = 990407;

        /// <summary>
        /// Humen male, profile 46, the default look, a pick in the bag and nothing worn, never saved anywhere (position
        /// 0, rotation 0: a brand-new character), no coins, no account membership.
        /// </summary>
        public static readonly Fixture Alpha = new(0x7D10_0000_0000_0001, "Alpha", 1, 1, 46, 0,
            Array.Empty<(uint, uint, uint)>(), "", Vector3.Zero, default, 0, 0, new DateTime(2016, 6, 4, 9, 30, 15), 0,
            new[] { (Pick, Inventory.BagContainer, 0u) }, MemberType: 0);

        /// <summary>
        /// Large humen female, profile 47, four customisations and a skin tint, a bio and chat bubble colours, chest armour,
        /// boots and a sword-and-shield worn (the shield goes out as the off hand), 250 Lumens, a stack of stone, saved
        /// position and rotation next to Alpha's spawn; a member account.
        /// </summary>
        public static readonly Fixture Bravo = new(0x7D10_0000_0000_0002, "Bravo", 5, 2, 47, 9,
            new[] { (1u, 5u, 0u), (2u, 12u, 3u), (4u, 2u, 7u), (9u, 31u, 1u) }, "Builder of bridges.",
            new Vector3(12.5f, 20f, -7.25f), Quaternion.Normalize(new Quaternion(0f, 0.3826834f, 0f, 0.9238795f)), 41, 1234,
            new DateTime(2016, 7, 1, 18, 5, 0), 250,
            new[] { (ChestArmour, Inventory.EquippedContainer, 3u), (Boots, Inventory.EquippedContainer, 7u),
                (SwordAndShield, Inventory.EquippedContainer, 2u), (Stone, Inventory.BagContainer, 1u), (Pick, Inventory.BagContainer, 2u) },
            MemberType: 2, Bubble: (0xFF8800, 0x101010, 2));

        /// <summary>
        /// Humen female, profile 46, one customisation, a glowing staff (ambient effect) and a grappling hook worn, 5
        /// Lumens, saved far from the others; an admin by character name (the world's Admins setting), a trial member.
        /// </summary>
        public static readonly Fixture Charlie = new(0x7D10_0000_0000_0003, "Charlie", 1, 2, 46, 4,
            new[] { (3u, 8u, 2u) }, "", new Vector3(-310f, 64.5f, 1022.75f), Quaternion.Identity, 3, 15,
            new DateTime(2016, 5, 30, 23, 59, 59), 5,
            new[] { (GlowingStaff, Inventory.EquippedContainer, 2u), (GrapplingHook, Inventory.EquippedContainer, 8u),
                (Pick, Inventory.BagContainer, 0u) },
            MemberType: 1);

        public static readonly Fixture[] Fixtures = { Alpha, Bravo, Charlie };

        /// <summary>The item definitions the fixtures use.</summary>
        private void DefineItems()
        {
            World.Define(new ItemDefinitionManager.ItemDefinition { Id = ChestArmour, EquipSlotId = 8, ModelFile = "Armor_Chest_Golden_A.adr",
                TintAlias = "Tint_Golden_Chest" });
            World.Define(new ItemDefinitionManager.ItemDefinition { Id = Boots, EquipSlotId = 4, ModelFile = "Armor_Feet_Golden_A.adr" });
            World.Define(new ItemDefinitionManager.ItemDefinition { Id = SwordAndShield, EquipSlotId = 2, ModelFile = "Wield_Blade1H_Golden.adr",
                SecondaryModelFile = "Wield_Shield_Golden.adr", SecondaryTintAlias = "Shield_Golden" });
            World.Define(new ItemDefinitionManager.ItemDefinition { Id = GlowingStaff, EquipSlotId = 2, ModelFile = "Wield_Staff_Golden.adr",
                AmbientEffect = 4321 });
            World.Define(new ItemDefinitionManager.ItemDefinition { Id = GrapplingHook, EquipSlotId = 5, ModelFile = "Grapple_Golden.adr" });
            World.Define(new ItemDefinitionManager.ItemDefinition { Id = Pick, ModelFile = "Tool_Pick_Golden.adr", MaxStack = 1 });
            World.Define(new ItemDefinitionManager.ItemDefinition { Id = Stone, MaxStack = 1000 });
        }

        /// <summary>
        /// The fixture's account (membership from <see cref="Fixture.MemberType"/>, valid for a year of the manual clock).
        /// </summary>
        public static AccountModel Account(Fixture f) => new()
        {
            Id = 0x5100 + (f.Guid & 0xFF),
            Username = f.Name.ToLowerInvariant() + "-account",
            MemberType = f.MemberType,
            MemberUntil = f.MemberType == 0 ? null : ManualClock.DefaultStart.AddYears(1),
            TrialKeyMailed = true
        };

        /// <summary>
        /// The character row of a fixture as the gateway hands it to the zone (<see cref="WorldSession.OnCharacterLogin"/>):
        /// identity, look, saved spot, counters and items (fresh item guids from <see cref="FakeWorld.Item"/>).
        /// </summary>
        public static CharacterModel Character(Fixture f)
        {
            var character = new CharacterModel
            {
                Id = f.Guid, AccountId = 0x5100 + (f.Guid & 0xFF), Name = f.Name, Race = f.Race, Gender = f.Gender,
                ProfileTypeId = f.Profile, SkinTint = f.SkinTint, Bio = f.Bio, ZoneId = Zone,
                PositionX = f.Position.X, PositionY = f.Position.Y, PositionZ = f.Position.Z,
                RotationX = f.Rotation.X, RotationY = f.Rotation.Y, RotationZ = f.Rotation.Z, RotationW = f.Rotation.W,
                LoginCount = f.LoginCount, PlayedMinutes = f.PlayedMinutes, CreateTime = f.Created
            };
            if (f.Bubble is { } bubble)
                (character.ChatBubbleForeground, character.ChatBubbleBackground, character.ChatBubbleSize) = bubble;
            foreach ((uint slot, uint option, uint tint) in f.Look)
                character.Customisation.Add(new CharacterCustomisationModel { Id = f.Guid, Slot = slot, Option = option, Tint = tint });
            foreach ((uint definition, uint container, uint slot) in f.Items)
            {
                CharacterItemModel item = FakeWorld.Item(definition, definition == Stone ? 120u : 1u, container, slot);
                item.CharacterId = f.Guid;
                character.Items.Add(item);
            }
            if (f.Coins > 0)
            {
                CharacterItemModel coins = FakeWorld.Item(Inventory.CurrencyItem, f.Coins, Inventory.CurrencyContainer, 0);
                coins.CharacterId = f.Guid;
                character.Items.Add(coins);
            }
            return character;
        }

        /// <summary>
        /// A fixture's zone connection before its login: a new session on its account, nothing loaded yet (guid 0, no
        /// character), as the gateway's AttachConnection makes it. <see cref="WorldSession.OnCharacterLogin"/> follows.
        /// </summary>
        public WorldSession Connect(Fixture f)
        {
            WorldSession session = World.Session(f.Guid, f.Name, Account(f));
            session.SetPlayerGuidForTests(0);
            session.CharacterForTests = null;
            session.SetInventoryForTests(null);
            return session;
        }

        /// <summary>
        /// A fixture logged in (<see cref="WorldSession.OnCharacterLogin"/>: the character loaded and SendSelf built) with
        /// what it queued taken out; not in the world yet.
        /// </summary>
        public WorldSession LoggedIn(Fixture f)
        {
            WorldSession session = Connect(f);
            session.OnCharacterLogin(Character(f));
            FakeWorld.Drain(session);
            return session;
        }

        /// <summary>
        /// A fixture all the way in the world, as its client brings it there: login, ClientIsReady, ClientFinishedLoading,
        /// a full movement update at its saved spot (PlayerManager.Enter) and the loading screen's drop (ClientLoading 0);
        /// everything it and the others were sent on the way is taken out.
        /// </summary>
        public WorldSession InWorld(Fixture f, params WorldSession[] others)
        {
            WorldSession session = LoggedIn(f);
            FakeWorld.Feed(session, ZoneWire.Of<ClientIsReady>(Array.Empty<byte>()));
            FakeWorld.Feed(session, ZoneWire.Of<ClientFinishedLoading>(Array.Empty<byte>()));
            FakeWorld.Feed(session, PlayerGoldenFrames.Full(f.Position, f.Rotation == default ? Quaternion.Identity : f.Rotation,
                Vector3.Zero, PlayerGoldenFrames.OnGround), Channel.PositionUpdate);
            FakeWorld.Feed(session, ZoneWire.Of<PlayerUpdateLoading>(new byte[] { 0 }));
            FakeWorld.Drain(session);
            foreach (WorldSession other in others)
                FakeWorld.Drain(other);
            return session;
        }

        /// <summary>
        /// A session that is never in the world, used to turn a built message into its wire packet through the server's
        /// own send path (<see cref="WireOf"/>).
        /// </summary>
        public WorldSession Carrier => carrier ??= World.Session(0x7D1F_0000_0000_0001, "Carrier");
        private WorldSession carrier;

        /// <summary>
        /// The wire packet(s) of messages as the server sends them: queued on <see cref="Carrier"/> and flushed (opcode
        /// lookup, header width and body as <see cref="WorldSession.Flush"/> writes them).
        /// </summary>
        public List<byte[]> WireOf(params IWritable[] messages)
        {
            FakeWorld.Drain(Carrier);
            foreach (IWritable message in messages)
                Carrier.EnqueueMessage(message);
            return FakeWorld.Drain(Carrier);
        }

        // ------------------------------------------------------------------------------------------------ the time zone

        /// <summary>
        /// SendSelf's creation date is the character row's local time as a moment (BuildSendToSelfPacket, through
        /// <c>GameClock.FromLocalTime</c>: the database stores the server's local time). On a server that uses the
        /// machine's time zone; under the goldens' manual clock it reads the local time as UTC, so the golden holds the
        /// same value on every machine (docs/refactor-plan.md, "Phase 1 safety nets"). This check finds that UTC value
        /// exactly once in the packets and returns them unchanged: a layout change that moved or dropped the field, or
        /// a send that went back to the machine's zone, fails here with a clear message instead of as a byte diff.
        /// </summary>
        public static List<byte[]> ExpectCreationDate(List<byte[]> packets, Fixture f)
        {
            ulong utc = (ulong)new DateTimeOffset(DateTime.SpecifyKind(f.Created, DateTimeKind.Utc)).ToUnixTimeSeconds();
            byte[] find = BitConverter.GetBytes(utc);
            int found = 0;
            foreach (byte[] packet in packets)
                for (int i = 0; i + 8 <= packet.Length; i++)
                    if (packet.AsSpan(i, 8).SequenceEqual(find))
                    {
                        found++;
                        i += 7;
                    }
            Assert.True(found == 1, $"{f.Name}'s creation date as UTC ({utc}) found {found} times in the packets, expected once");
            return packets;
        }

        // ------------------------------------------------------------------------------------------------ tables

        /// <summary>A game table with these rows (keyed by each row's first property, as the table files are).</summary>
        public static GameTable<T> Table<T>(params T[] rows) where T : class, new()
        {
            // GameTable<T> only loads from a file; an uninitialised one with its row dictionary set (through its seam,
            // Shared/GameTable/GameTable.TestSeams.cs) is the same table. The row's first property is the id column, as
            // the table loader reads it (a public property of the row type, not private state).
            var table = (GameTable<T>)RuntimeHelpers.GetUninitializedObject(typeof(GameTable<T>));
            PropertyInfo id = typeof(T).GetProperties()[0];
            var entries = new Dictionary<ulong, T>();
            foreach (T row in rows)
                entries[Convert.ToUInt64(id.GetValue(row))] = row;
            table.EntriesForTests = entries;
            return table;
        }

        /// <summary>
        /// The fixture tables: profile 46 (humen, models 390 / 392) and 47 (large humen, models 391 / 393) with invented
        /// camera and capsule values, two default action slots (the pick by definition on bar 0 slot 0, empty bar 1), and
        /// no recipes (so SendSelf's recipe block and the crafting records are empty). Every other table stays as it was
        /// (unloaded in tests): the code that reads them is not on the login path.
        /// </summary>
        private static Action UseTables()
        {
            GameTableManager t = GameTableManager.Instance;
            // The tables' setters are private: their seams (Shared/GameTable/GameTableManager.TestSeams.cs) set them.
            var before = (t.ProfileDefinitionsForTests, t.ActionSlotDefinitionsForTests, t.RecipesForTests, t.RecipeComponentsForTests,
                t.RecipeRecipeComponentMapsForTests, t.CraftingStationRecipeMappingsForTests);
            t.ProfileDefinitionsForTests = Table(
                    new ProfileDefinitionEntry { Id = 46, NameId = 571666, ProfileType = 3, FactionId = 1, MaleModelId = 390, FemaleModelId = 392,
                        StandCameraHeight = 2.5f, CrouchCameraHeight = 1.25f, LineOfSightHeight = 2.4f, CapsuleRadius = 0.45f, UiModelCameraId = 1,
                        Mass = 12f, CharSize = 2, Armor = 4, Feet = 1 },
                    new ProfileDefinitionEntry { Id = 47, NameId = 571667, ProfileType = 3, FactionId = 1, MaleModelId = 391, FemaleModelId = 393,
                        StandCameraHeight = 3.25f, CrouchCameraHeight = 1.75f, LineOfSightHeight = 3.1f, CapsuleRadius = 0.6f, UiModelCameraId = 2,
                        Mass = 20f, CharSize = 3, Armor = 2, Feet = 3, NoStrafe = true });
            t.ActionSlotDefinitionsForTests = Table(
                    new ActionSlotDefinitionEntry { Id = 1, BarId = 0, SlotId = 0, DefaultType = 1, DefaultValue = Pick },
                    new ActionSlotDefinitionEntry { Id = 2, BarId = 0, SlotId = 3, DefaultType = 0, DefaultValue = 0 });
            t.RecipesForTests = Table<RecipeEntry>();
            t.RecipeComponentsForTests = Table<RecipeComponentEntry>();
            t.RecipeRecipeComponentMapsForTests = Table<RecipeRecipeComponentMapEntry>();
            t.CraftingStationRecipeMappingsForTests = Table<CraftingStationRecipeMappingEntry>();
            // The same recipe tables, empty, in the shared GameTables facade (Phase 4 core step 2), so a caller that reads
            // them there (Player.SelfPacket's known recipes, the lanes' moved callers) sees what a GameTableManager
            // reader sees; put back exactly as they were.
            IReadOnlyDictionary<Type, object> facade = GameTables.SnapshotForTests();
            GameTables.UseForTests(new KeyedClientTable<RecipesRow>(Array.Empty<RecipesRow>()));
            GameTables.UseForTests(new KeyedClientTable<RecipeComponentsRow>(Array.Empty<RecipeComponentsRow>()));
            GameTables.UseForTests(new KeyedClientTable<RecipeRecipeComponentMapsRow>(Array.Empty<RecipeRecipeComponentMapsRow>()));
            GameTables.UseForTests(new KeyedClientTable<CraftingStationRecipeMappingsRow>(Array.Empty<CraftingStationRecipeMappingsRow>()));
            return () =>
            {
                (t.ProfileDefinitionsForTests, t.ActionSlotDefinitionsForTests, t.RecipesForTests, t.RecipeComponentsForTests,
                    t.RecipeRecipeComponentMapsForTests, t.CraftingStationRecipeMappingsForTests) = before;
                GameTables.RestoreForTests(facade);
            };
        }

        /// <summary>The shared settings with GameDataPath on an empty folder in the test output (restored after).</summary>
        private static Action UseGameDataFolder()
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "PlayerGoldenGameData");
            Directory.CreateDirectory(folder);
            IConfiguration before = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build();
            return () => SharedConfiguration.ConfigurationForTests = before;
        }

        /// <summary>
        /// A fresh in-process terrain service (no build sites; the terrain store holds whatever other tests edited, on
        /// their own test landscapes, never on <see cref="Zone"/>); the previous service and the two hooks its
        /// constructor sets are put back after.
        /// </summary>
        private static Action UseTerrain()
        {
            IEnvironmentServer before = EnvironmentServer.InstanceForTests;
            var sitesIn = OreVeins.SitesIn;
            var copiesChanged = TerrainLod.CopiesChanged;
            EnvironmentServer.Connect(new LocalEnvironmentServer((z, min, max) => new()));
            return () =>
            {
                EnvironmentServer.InstanceForTests = before;
                OreVeins.SitesIn = sitesIn;
                TerrainLod.CopiesChanged = copiesChanged;
            };
        }
    }

    /// <summary>
    /// A fingerprint of the game's static state, for the guard that a <see cref="PlayerGoldenWorld"/> leaves no filled
    /// cache behind (PlayerGoldenTests.PlayerGoldenWorld_LeavesNoCacheBehind): every static reference field of the game
    /// assemblies (WorldServer, EnvServer.Core, Shared) as "null", "set" or its element count for a collection.
    /// Compiler-made delegate caches (the <c>&lt;&gt;c</c> and <c>&lt;&gt;O</c> classes) are left out: they fill on first
    /// use and hold no data.
    /// </summary>
    internal static class StaticFingerprint
    {
        public static Dictionary<string, string> Take()
        {
            var state = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Assembly assembly in new[] { typeof(WorldSession).Assembly, typeof(TerrainStore).Assembly, typeof(GameClock).Assembly,
                ProtocolAssembly.Assembly })
                foreach (Type type in assembly.GetTypes())
                {
                    if (type.ContainsGenericParameters || type.FullName!.Contains("<>"))
                        continue;
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (field.IsLiteral || field.FieldType.IsValueType || field.GetCustomAttribute<ThreadStaticAttribute>() != null)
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
                        state[$"{type.FullName}.{field.Name}"] = value switch
                        {
                            null => "null",
                            ICollection collection => "count " + collection.Count,
                            _ => "set",
                        };
                    }
                }
            return state;
        }

        /// <summary>The fields whose fingerprint differs, as "name: before -> after".</summary>
        public static List<string> Changed(Dictionary<string, string> before, Dictionary<string, string> after)
            => after.Keys.Union(before.Keys).OrderBy(k => k, StringComparer.Ordinal)
                .Where(k => before.GetValueOrDefault(k) != after.GetValueOrDefault(k))
                .Select(k => $"{k}: {before.GetValueOrDefault(k) ?? "(none)"} -> {after.GetValueOrDefault(k) ?? "(none)"}")
                .ToList();
    }

    /// <summary>
    /// Empties a static field for the length of a test and puts its old value back, through the field's internal
    /// <c>*ForTests</c> seam: a field that can be replaced is set to null; a read-only dictionary or collection field
    /// (which cannot be replaced) is cleared and refilled with its old entries.
    /// </summary>
    internal static class StaticState
    {
        /// <summary>A replaceable field (its seam's getter and setter): set to null, its value put back after.</summary>
        public static Action Empty<T>(Func<T> get, Action<T> set) where T : class
        {
            T value = get();
            set(null);
            return () => set(value);
        }

        /// <summary>A read-only dictionary field (its seam, typed or a non-generic view): cleared, refilled after.</summary>
        public static Action EmptyTable(IDictionary dictionary)
        {
            // Through IDictionary's own enumerator: the generic one (what Cast would use) yields KeyValuePairs.
            var saved = new List<DictionaryEntry>();
            for (IDictionaryEnumerator entries = dictionary.GetEnumerator(); entries.MoveNext();)
                saved.Add(entries.Entry);
            dictionary.Clear();
            return () =>
            {
                dictionary.Clear();
                foreach (DictionaryEntry entry in saved)
                    dictionary[entry.Key] = entry.Value;
            };
        }

        /// <summary>A read-only collection field (a set or a list): cleared, refilled after in its old order.</summary>
        public static Action EmptyCollection<T>(ICollection<T> collection)
        {
            List<T> saved = collection.ToList();
            collection.Clear();
            return () =>
            {
                collection.Clear();
                foreach (T item in saved)
                    collection.Add(item);
            };
        }
    }
}
