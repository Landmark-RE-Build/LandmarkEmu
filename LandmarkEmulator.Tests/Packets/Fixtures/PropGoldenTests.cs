// PropGoldenTests.cs: the send-site and request goldens of PropBase 0xED (u8 sub), recorded on the code before the
// family got its models (Phase 4 lane L3, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// PropBase 0xED (u8 sub) of Game/Fixtures/Props and PropSettings, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Prop/World-Placement.hex</c>: a palette placement refused off a build site (PropData 2,
    ///     success false, error 10); one on the site (the spawn), its full data (Props.SendFull: LightweightToFull and
    ///     PropData 2 with the new-placement flag), then the placement cancelled before a re-zone
    ///     (Props.CancelPendingPlacement: the refusal with error 0, the prop removed);</item>
    ///   <item><c>World-UndoMove.hex</c>: UndoRedoNotification (0x10) of a move back on the site (Props.UndoMove), and
    ///     nothing for a move off it;</item>
    ///   <item><c>World-DevTint.hex</c>: PlayerUpdate 0x7A SetPropTint of the dev tint (Props.DevSetTint) and its reset;
    ///     <c>World-RespawnLook.hex</c>: a Respawn Point's look changed (Props.RespawnLookChanged), upright (Ability 0x27
    ///     sub 0x12 PlayAnim) and tilted (removed and spawned again);</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the owner, a visitor on the owner's site and a player further
    ///     off are sent (each player's packets in turn) for client packets fed through the receive path: Access (1), Save
    ///     (3), PickUp (5), Delete (7), RequestList (9), PropProcessorStateNotification (0x0C), Duplicate (0x0F),
    ///     PlacePropById (0x12), UpdatePropText (0x13) and EditPropTextRequest (0x14), SetTintRequest (0x16),
    ///     AvailableTintsRequest (0x18), SetPropName (0x19), SetPropEnable (0x1A), EditSettingsRequest (0x1B),
    ///     NpcDialogResponse (0x1D), an unknown sub; their refusals, short and over-long bodies; and the build menu's
    ///     name label taken down by a prop request (not by 0x0C).</item>
    /// </list>
    /// The settings window of a placed prop (EditSettingsReply 0x1C with settings) needs the client's site-game tables,
    /// which the tests do not ship; only its refusal is recorded.
    /// </summary>
    public sealed class PropGoldenTests
    {
        private const ulong Owner = 0x7D80_0001, Visitor = 0x7D80_0002, Far = 0x7D80_0003;
        private const ulong Prop = 0x7D8F_0001, Missing = 0x7D8F_0099;
        /// <summary>A prop definition only these tests know (its model listed for the palette while a test runs).</summary>
        private const uint Chair = 0x7D81, ChairModel = 0x7D82, Unknown = 0x7D8E;
        private static ulong nextClaim = 0x7D85_0000;

        private static byte[] Wire(byte sub, byte[] body) => ZoneWire.Of(ZoneMessageOpcode.PropBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] Guid(ulong guid) => BitConverter.GetBytes(guid);

        /// <summary>A Save body as the client writes it (FUN_142f08c10): u32, u8, u64 prop, u32, six vectors, u8, u64, u8.</summary>
        private static byte[] SaveBody(ulong guid, Vector3 to)
        {
            var layout = new Layout().U32(0).U8(1).U64(guid).U32(0).Vec4(to.X, to.Y, to.Z, 1f).Vec4(0f, 0f, 0f, 1f).Vec4(1f, 1f, 1f, 1f);
            for (int i = 0; i < 3; i++)
                layout.Vec4(0f, 0f, 0f, 0f);
            return layout.U8(0).U64(0).U8(0).ToArray();
        }

        /// <summary>A build site of <paramref name="owner"/> on the scene's landscape, <paramref name="half"/> dm each way around a spot.</summary>
        private static ClaimModel AddClaim(ulong owner, Vector3 centre, double half = 400)
        {
            var g = TerrainEdits.ToGlobal(centre);
            var claim = new ClaimModel
            {
                Id = System.Threading.Interlocked.Increment(ref nextClaim), ZoneId = TickScene.Zone, OwnerGuid = owner,
                MinX = g.X - half, MinY = g.Y - half, MinZ = g.Z - half, MaxX = g.X + half, MaxY = g.Y + half, MaxZ = g.Z + half
            };
            lock (Private.Field(typeof(Claims), "sync"))
                ((List<ClaimModel>)Private.Field(typeof(Claims), "claims")).Add(claim);
            return claim;
        }

        private static void RemoveClaim(ClaimModel claim)
        {
            lock (Private.Field(typeof(Claims), "sync"))
                ((List<ClaimModel>)Private.Field(typeof(Claims), "claims")).Remove(claim);
        }

        /// <summary>
        /// The palette knows <see cref="Chair"/> (Props' model table, filled from the prop definitions at start-up, and a
        /// PropDefs row that allows a name) until the returned scope ends; and what a placement or a take-down reads
        /// from the client's tables and the database, which tests don't have, is stood in for: no Link kind for the
        /// test props, the story-tool links and the prop settings loaded (none), as Rules/SelectionOffsetTests does.
        /// </summary>
        private static IDisposable KnowChair()
        {
            var models = (Dictionary<uint, uint>)Private.Field(typeof(Props), "propModels");
            lock (models)
                models[Chair] = ChairModel;
            lock (StoryTools.KindCacheForTests)
                foreach (uint id in new[] { Chair, Unknown })
                    StoryTools.KindCacheForTests[id] = null;
            // The chair's PropDefs row, in the shared facade (GameTables) every Fixtures reader uses.
            GameTables.UseForTests(new KeyedClientTable<PropDefsRow>(new[] { new PropDefsRow { Id = Chair, NameStringId = 0x7D83, AllowUserRename = true } }));
            bool linksLoaded = StoryTools.LoadedForTests;
            Dictionary<uint, PropSettings.Definition> settings = PropSettings.DefinitionsForTests;
            StoryTools.LoadedForTests = true;
            PropSettings.DefinitionsForTests ??= new Dictionary<uint, PropSettings.Definition>();
            // The client's gameData/*.txt tables on an empty folder (no placement packs), as Support/PlayerGoldenWorld.
            string folder = Path.Combine(AppContext.BaseDirectory, "PlayerGoldenGameData");
            Directory.CreateDirectory(folder);
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            // The site-game tables those reads cache (InstancedGames' roles, rules ...) go back to unloaded afterwards, so
            // later tests see the tables as before.
            var games = new DefinitionsStaticState(typeof(InstancedGames));
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build();
            return new Undo(() =>
            {
                games.Dispose();
                SharedConfiguration.ConfigurationForTests = configuration;
                lock (models)
                    models.Remove(Chair);
                lock (StoryTools.KindCacheForTests)
                    foreach (uint id in new[] { Chair, Unknown })
                        StoryTools.KindCacheForTests.Remove(id);
                GameTables.ResetForTests();
                StoryTools.LoadedForTests = linksLoaded;
                PropSettings.DefinitionsForTests = settings;
            });
        }

        private sealed class Undo : IDisposable
        {
            private readonly Action undo;
            public Undo(Action undo) => this.undo = undo;
            public void Dispose() => undo();
        }

        /// <summary>The build menu's name label up for <paramref name="session"/> over a prop (Props.ShowMenuName's state;
        /// its name comes from the client's prop names, which the tests do not ship).</summary>
        private static void ShowLabel(WorldSession session, ulong guid)
        {
            object shown = Activator.CreateInstance(Private.Nested(typeof(Props), "MenuNameShown"), guid, TickScene.Zone, DateTime.MaxValue);
            PlayerKeyed labels = Private.Keyed(typeof(Props), "menuNames");
            lock (Private.Field(typeof(Props), "menuNameSync"))
                labels[session] = shown;
        }

        [Fact]
        public void World_Placement_MatchesTheGolden()
        {
            using var scene = new TickScene(c => c.FreeBuild = true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            using IDisposable chair = KnowChair();
            Vector3 at = TickScene.GroundCentre;
            WorldSession owner = scene.AddPlayer(Owner, "Owner", at);
            FakeWorld.Drain(owner);
            var packets = new List<byte[]>();
            Assert.Null(Props.BeginPlacement(owner.Player, Chair));          // no build site here: refused (10)
            packets.AddRange(FakeWorld.Drain(owner));
            ClaimModel site = AddClaim(Owner, at);
            try
            {
                Props.PlacedProp placing = Props.BeginPlacement(owner.Player, Chair);
                Assert.NotNull(placing);
                packets.AddRange(FakeWorld.Drain(owner));
                Assert.True(Props.SendFull(owner.Player, placing.Spawn.Guid));
                packets.AddRange(FakeWorld.Drain(owner));
                Assert.True(Props.CancelPendingPlacement(owner.Player));
                packets.AddRange(FakeWorld.Drain(owner));
            }
            finally
            {
                RemoveClaim(site);
            }
            Golden.MatchPackets("Packets/Prop/World-Placement", packets,
                "PropBase 0xED sub 2 PropData: a refused placement, a placement's full data, a cancelled placement (PropGoldenTests).");
        }

        [Fact]
        public void World_UndoMove_MatchesTheGolden()
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            using IDisposable chair = KnowChair();
            Vector3 at = TickScene.GroundCentre;
            Props.PlacedProp prop = PlacedProps.PlaceOwned(Prop, Chair, Owner, at + new Vector3(2f, 0f, 2f));
            WorldSession owner = scene.AddPlayer(Owner, "Owner", at);
            FakeWorld.Drain(owner);
            ClaimModel site = AddClaim(Owner, at);
            try
            {
                var back = new Props.Transform(new Vector4(at + new Vector3(3f, 0f, 1f), 1f), new Vector4(0f, 0.5f, 0f, 0.866f), new Vector4(1.5f, 1.5f, 1.5f, 1f));
                Assert.True(Props.UndoMove(owner.Player, Prop, back));
                var away = new Props.Transform(new Vector4(at + new Vector3(500f, 0f, 0f), 1f), new Vector4(0f, 0f, 0f, 1f), new Vector4(1f, 1f, 1f, 1f));
                Assert.False(Props.UndoMove(owner.Player, Prop, away));
                Golden.MatchPackets("Packets/Prop/World-UndoMove", FakeWorld.Drain(owner),
                    "PropBase 0xED sub 0x10 UndoRedoNotification of a move back (PropGoldenTests).");
            }
            finally
            {
                RemoveClaim(site);
                PlacedProps.Remove(new[] { prop });
            }
        }

        /// <summary>
        /// The dev tint (Props.DevSetTint, the dev command "proptint"): PlayerUpdate 0x7A SetPropTint to the owner and the
        /// visitor near the prop, for a tint and its reset; nothing for an unknown guid.
        /// </summary>
        [Fact]
        public void World_DevTint_MatchesTheGolden()
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            using IDisposable chair = KnowChair();
            Vector3 at = TickScene.GroundCentre;
            Props.PlacedProp prop = PlacedProps.PlaceOwned(Prop, Chair, Owner, at + new Vector3(2f, 0f, 2f));
            WorldSession owner = scene.AddPlayer(Owner, "Owner", at);
            WorldSession visitor = scene.AddPlayer(Visitor, "Visitor", at + new Vector3(3f, 0f, 0f));
            WorldSession far = scene.AddPlayer(Far, "Far", at + new Vector3(300f, 0f, 0f));
            WorldSession[] players = { owner, visitor, far };
            var packets = new List<byte[]>();
            foreach (WorldSession p in players)
                FakeWorld.Drain(p);
            try
            {
                Props.DevSetTint(Prop, "GlobalTint_OrchidBlue");
                Props.DevSetTint(Prop, null);
                Props.DevSetTint(Missing, "GlobalTint_OrchidBlue");
                foreach (WorldSession p in players)
                    packets.AddRange(FakeWorld.Drain(p));
            }
            finally
            {
                PlacedProps.Remove(new[] { prop });
            }
            Golden.MatchPackets("Packets/Prop/World-DevTint", packets,
                "PlayerUpdate 0x26 sub 0x7A SetPropTint of the dev tint: a tint, its reset, an unknown guid; each player's packets in turn (PropGoldenTests).");
        }

        /// <summary>
        /// A Respawn Point's "Enabled" look changed (Props.RespawnLookChanged, from StoryTools' prop state): an upright
        /// point plays AbilityPlayAnim 848 on the prop, facing along its own forward, for the owner and the visitor near
        /// it; a tilted one is removed and spawned again instead; then nothing for a prop that is no respawn point.
        /// </summary>
        [Fact]
        public void World_RespawnLook_MatchesTheGolden()
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            using IDisposable chair = KnowChair();
            Vector3 at = TickScene.GroundCentre;
            lock (StoryTools.KindCacheForTests)
                StoryTools.KindCacheForTests[StoryTools.RespawnPointProp] = null;
            Props.PlacedProp point = PlacedProps.PlaceOwned(Prop, StoryTools.RespawnPointProp, Owner, at + new Vector3(2f, 0f, 2f));
            Props.PlacedProp plain = PlacedProps.PlaceOwned(Missing, Chair, Owner, at + new Vector3(1f, 0f, 1f));
            WorldSession owner = scene.AddPlayer(Owner, "Owner", at);
            WorldSession visitor = scene.AddPlayer(Visitor, "Visitor", at + new Vector3(3f, 0f, 0f));
            WorldSession far = scene.AddPlayer(Far, "Far", at + new Vector3(300f, 0f, 0f));
            WorldSession[] players = { owner, visitor, far };
            var packets = new List<byte[]>();
            void Take()
            {
                foreach (WorldSession p in players)
                    packets.AddRange(FakeWorld.Drain(p));
            }
            foreach (WorldSession p in players)
                FakeWorld.Drain(p);
            try
            {
                point.Spawn.Rotation = new Vector4(0f, 0.5f, 0f, 0.866f);   // upright, turned about the vertical
                Props.RespawnLookChanged(Prop);
                Take();
                point.Spawn.Rotation = new Vector4(0.3f, 0f, 0f, 0.954f);   // tilted
                Props.RespawnLookChanged(Prop);
                Take();
                Props.RespawnLookChanged(Missing);
                Take();
            }
            finally
            {
                PlacedProps.Remove(new[] { point, plain });
                lock (StoryTools.KindCacheForTests)
                    StoryTools.KindCacheForTests.Remove(StoryTools.RespawnPointProp);
            }
            Golden.MatchPackets("Packets/Prop/World-RespawnLook", packets,
                "A Respawn Point's look: upright (Ability 0x27 sub 0x12 PlayAnim), tilted (removed, spawned again), not a respawn point; each player's packets in turn per step (PropGoldenTests).");
        }

        public static IEnumerable<object[]> Requests
            => new[]
            {
                "Access", "AccessVisitor", "AccessMissing", "AccessShort",
                "Save", "SaveLeading", "SaveOffSite", "SaveVisitor", "SaveShort",
                "PickUp", "PickUpRecycle", "PickUpVisitor", "PickUpShort", "Delete", "DeleteMissing",
                "RequestList", "ProcessorState", "Duplicate", "DuplicateMissing",
                "PlaceById", "PlaceByIdUnknown", "PlaceByIdShort",
                "Text", "TextVisitor", "TextShort", "TextOverrun",
                "Tint", "TintMany", "TintShort", "Tints",
                "Name", "NameNoProp", "NameShort", "NameOverrun",
                "Enable", "EnableShort", "Settings", "SettingsShort",
                "Dialog", "DialogShort", "UnknownSub", "Label", "LabelProcessorState",
            }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var scene = new TickScene(c => c.FreeBuild = true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            using IDisposable chair = KnowChair();
            Vector3 at = TickScene.GroundCentre;
            Props.PlacedProp prop = PlacedProps.PlaceOwned(Prop, Chair, Owner, at + new Vector3(2f, 0f, 2f));
            WorldSession owner = scene.AddPlayer(Owner, "Owner", at);
            WorldSession visitor = scene.AddPlayer(Visitor, "Visitor", at + new Vector3(3f, 0f, 0f));
            WorldSession far = scene.AddPlayer(Far, "Far", at + new Vector3(300f, 0f, 0f));
            WorldSession[] players = { owner, visitor, far };
            ClaimModel site = AddClaim(Owner, at);
            var packets = new List<byte[]>();
            void Take()
            {
                foreach (WorldSession p in players)
                    packets.AddRange(FakeWorld.Drain(p));
            }
            Take();
            packets.Clear();
            try
            {
                switch (name)
                {
                    case "Access":
                        FakeWorld.Feed(owner, Wire(0x01, new Layout().U64(Prop).U64(0).U32(0).ToArray()));
                        break;
                    case "AccessVisitor":
                        FakeWorld.Feed(visitor, Wire(0x01, Guid(Prop)));
                        break;
                    case "AccessMissing":
                        FakeWorld.Feed(owner, Wire(0x01, Guid(Missing)));
                        break;
                    case "AccessShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x01, new byte[7]));
                        break;
                    case "Save":
                        FakeWorld.Feed(owner, Wire(0x03, SaveBody(Prop, at + new Vector3(4f, 0f, 4f))));
                        break;
                    case "SaveLeading":
                        FakeWorld.FeedUnchecked(owner, Wire(0x03, new byte[] { 9, 8, 7 }.Concat(SaveBody(Prop, at + new Vector3(5f, 0f, 5f))).ToArray()));
                        break;
                    case "SaveOffSite":
                        FakeWorld.Feed(owner, Wire(0x03, SaveBody(Prop, at + new Vector3(200f, 0f, 0f))));
                        break;
                    case "SaveVisitor":
                        FakeWorld.Feed(visitor, Wire(0x03, SaveBody(Prop, at + new Vector3(4f, 0f, 4f))));
                        break;
                    case "SaveShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x03, SaveBody(Prop, at).Skip(1).ToArray()));
                        break;
                    case "PickUp":
                        FakeWorld.Feed(owner, Wire(0x05, new Layout().U64(Prop).U8(0).ToArray()));
                        break;
                    case "PickUpRecycle":
                        FakeWorld.Feed(owner, Wire(0x05, new Layout().U64(Prop).U8(1).ToArray()));
                        break;
                    case "PickUpVisitor":
                        FakeWorld.Feed(visitor, Wire(0x05, new Layout().U64(Prop).U8(0).ToArray()));
                        break;
                    case "PickUpShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x05, new byte[5]));
                        break;
                    case "Delete":
                        FakeWorld.Feed(owner, Wire(0x07, Guid(Prop)));
                        break;
                    case "DeleteMissing":
                        FakeWorld.Feed(owner, Wire(0x07, new Layout().U64(Missing).U8(1).ToArray()));
                        break;
                    case "RequestList":
                        FakeWorld.Feed(owner, Wire(0x09, new Layout().Str("chair").ToArray()));
                        break;
                    case "ProcessorState":
                        FakeWorld.Feed(owner, Wire(0x0C, new Layout().U32(3).U64(Prop).U32(1).ToArray()));
                        break;
                    case "Duplicate":
                        prop.CustomName = "Big Chair";
                        FakeWorld.Feed(owner, Wire(0x0F, new Layout().U64(Prop).U64(Owner).U8(0).U8(0).ToArray()));
                        break;
                    case "DuplicateMissing":
                        FakeWorld.Feed(owner, Wire(0x0F, Guid(Missing)));
                        break;
                    case "PlaceById":
                        FakeWorld.Feed(owner, Wire(0x12, BitConverter.GetBytes(Chair)));
                        break;
                    case "PlaceByIdUnknown":
                        FakeWorld.Feed(owner, Wire(0x12, BitConverter.GetBytes(Unknown).Concat(new byte[] { 1, 2 }).ToArray()));
                        break;
                    case "PlaceByIdShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x12, new byte[3]));
                        break;
                    case "Text":
                        FakeWorld.Feed(owner, Wire(0x13, new Layout().U64(Prop).Str("Welcome ~[~B~]~home~[~/B~]~").ToArray()));
                        FakeWorld.Feed(owner, Wire(0x14, Guid(Prop)));
                        break;
                    case "TextVisitor":
                        prop.Text = "Keep out";
                        FakeWorld.Feed(visitor, Wire(0x13, new Layout().U64(Prop).Str("Come in").ToArray()));
                        FakeWorld.Feed(visitor, Wire(0x14, new Layout().U64(Prop).U32(5).ToArray()));
                        FakeWorld.Feed(visitor, Wire(0x14, Guid(Missing)));
                        break;
                    case "TextShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x13, new byte[11]));
                        FakeWorld.FeedUnchecked(owner, Wire(0x14, new byte[7]));
                        break;
                    case "TextOverrun":
                        FakeWorld.FeedUnchecked(owner, Wire(0x13, new Layout().U64(Prop).U32(50).Raw(1, 2, 3).ToArray()));
                        break;
                    case "Tint":
                    {
                        PropTintValue tint = Defs.PropTints.InOrder.First();
                        FakeWorld.Feed(owner, Wire(0x16, new Layout().U32(2).U64(Prop).U64(Missing).U64(Owner).U32(tint.AliasHash).ToArray()));
                        FakeWorld.Feed(owner, Wire(0x16, new Layout().U32(1).U64(Prop).U64(Owner).U32(tint.AliasHash).ToArray()));
                        FakeWorld.Feed(visitor, Wire(0x16, new Layout().U32(1).U64(Prop).U64(Visitor).U32(0).ToArray()));
                        FakeWorld.Feed(owner, Wire(0x16, new Layout().U32(1).U64(Prop).U64(Owner).U32(0).Raw(4, 4).ToArray()));
                        break;
                    }
                    case "TintMany":
                        FakeWorld.Feed(owner, Wire(0x16, new Layout().U32(300).U64(Prop).U64(Owner).U32(0).ToArray()));
                        break;
                    case "TintShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x16, new byte[3]));
                        FakeWorld.FeedUnchecked(owner, Wire(0x16, new Layout().U32(1).U64(Prop).U64(Owner).ToArray()));
                        break;
                    case "Tints":
                        FakeWorld.Feed(owner, Wire(0x18, Array.Empty<byte>()));
                        FakeWorld.Feed(visitor, Wire(0x18, new byte[] { 1, 2 }));
                        break;
                    case "Name":
                        FakeWorld.Feed(owner, Wire(0x19, new Layout().Str("  Throne  ").U64(Prop).ToArray()));
                        FakeWorld.Feed(visitor, Wire(0x19, new Layout().Str("Mine").U64(Prop).ToArray()));
                        FakeWorld.Feed(owner, Wire(0x19, new Layout().Str(new string('x', 140)).U64(Prop).U8(7).ToArray()));
                        break;
                    case "NameNoProp":
                        FakeWorld.Feed(owner, Wire(0x19, new Layout().Str("Chairs").Raw(1, 2).ToArray()));
                        break;
                    case "NameShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x19, new byte[11]));
                        break;
                    case "NameOverrun":
                        FakeWorld.FeedUnchecked(owner, Wire(0x19, new Layout().U32(60).U64(Prop).ToArray()));
                        break;
                    case "Enable":
                        FakeWorld.Feed(owner, Wire(0x1A, new Layout().U64(Prop).Bool(false).ToArray()));
                        FakeWorld.Feed(owner, Wire(0x1A, new Layout().U64(Prop).Bool(false).ToArray()));
                        FakeWorld.Feed(visitor, Wire(0x1A, new Layout().U64(Prop).Bool(true).ToArray()));
                        FakeWorld.Feed(owner, Wire(0x1A, new Layout().U64(Prop).Bool(true).U32(9).ToArray()));
                        break;
                    case "EnableShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x1A, Guid(Prop)));
                        break;
                    case "Settings":
                        FakeWorld.Feed(owner, Wire(0x1B, Guid(Missing)));
                        FakeWorld.Feed(visitor, Wire(0x1B, new Layout().U64(Missing).U32(1).ToArray()));
                        break;
                    case "SettingsShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x1B, new byte[7]));
                        break;
                    case "Dialog":
                        FakeWorld.Feed(owner, Wire(0x1D, new Layout().U64(0x7D8D_0001).Bool(true).ToArray()));
                        FakeWorld.Feed(owner, Wire(0x1D, new Layout().U64(0x7D8D_0002).Bool(false).U8(3).ToArray()));
                        break;
                    case "DialogShort":
                        FakeWorld.FeedUnchecked(owner, Wire(0x1D, Guid(0x7D8D_0001)));
                        break;
                    case "UnknownSub":
                        FakeWorld.Feed(owner, Wire(0x02, Guid(Prop)));
                        FakeWorld.Feed(owner, Wire(0x20, Array.Empty<byte>()));
                        break;
                    case "Label":
                        ShowLabel(owner, Prop);
                        FakeWorld.FeedUnchecked(owner, Wire(0x01, new byte[3]));   // even a request too short to read
                        ShowLabel(owner, Prop);
                        FakeWorld.Feed(owner, Wire(0x02, Array.Empty<byte>()));    // and an unknown sub
                        break;
                    case "LabelProcessorState":
                        ShowLabel(owner, Prop);
                        FakeWorld.Feed(owner, Wire(0x0C, new Layout().U32(3).U64(Prop).U32(1).ToArray()));
                        break;
                    default:
                        throw new ArgumentException(name);
                }
                Take();
            }
            finally
            {
                RemoveClaim(site);
                PlacedProps.Remove(new[] { prop });
            }
            Golden.MatchPackets($"Packets/Prop/World-Request-{name}", packets,
                $"What the players are sent for PropBase 0xED requests, case {name} (PropGoldenTests).");
        }

        /// <summary>
        /// A sub without a model (the client sends none) goes to the family's fallback, PropHandler.Other (which counts it
        /// unanswered and logs it at debug level, as the retired legacy PropRequest handler did), and nothing is sent.
        /// </summary>
        [Fact]
        public void AnUnknownSub_GoesToTheFamilysFallback()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            byte[] wire = Wire(0x02, new byte[8]);
            Assert.Equal(ZoneDispatchOutcome.Fallback, ZoneMessageManager.Instance.Dispatcher.Decode(owner, wire, Direction.ToServer).Outcome);
            FakeWorld.Feed(owner, wire);
            Assert.Empty(FakeWorld.Drain(owner));
        }
    }
}
