// TemplateGoldenTests.cs: the send-site and request goldens of TemplateBase 0xF0 (u8 sub), recorded on the code before
// the family got its models (Phase 4 lane L7, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// TemplateBase 0xF0 (u8 sub) of Game/Construction/Templates, TemplateInstances, DesignMaterials and DesignItems, as
    /// whole wire packets. A player's own designs are character-database rows, which the empty golden database cannot
    /// hold, so the designs these goldens reach are a Starter Castle piece (a default one, which every character has; its
    /// model is put in the starter cache for the test, as if read from its .otd) and the unknown-design answers:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Template/World-List.hex</c>: EnvironmentListResponse (2) {u32 n × TemplateBasicData,
    ///     u64} at zone-in;</item>
    ///   <item><c>World-Added.hex</c>: SaveTemplateResponse (3) {bool ok, TemplateBasicData} of a piece added, and of a
    ///     save refused (no materials);</item>
    ///   <item><c>World-Updated.hex</c>: UpdateTemplateResponse (0xC) {TemplateBasicData} (nothing for an unknown
    ///     design);</item>
    ///   <item><c>World-Learned.hex</c>: EnvironmentAddOwnershipResponse (0x11) {u64, u64, bool, u64, str} with a name
    ///     and without;</item>
    ///   <item><c>World-Details.hex</c>: EnvironmentInstanceDetailsResponse (0x13) of a placed design whose owner no
    ///     longer has it (the guid-only TemplateBasicData) and of the placed piece;</item>
    ///   <item><c>World-Requests.txt</c>: what the sender is sent for client packets fed through the receive path:
    ///     ListRequest (1), VoxelDataRequest (4), DeleteTemplate (6), rename (0xA), GetInstanceDetailsRequest (0x12),
    ///     ExportToItemRequest (0x1B), the materials DataRequest (0x1D) and PurchaseMissing (0x1F), each for the piece,
    ///     an unknown design, short and over-long bodies, and unknown subs (the Lumen Station's bundles from empty
    ///     tables, so the materials offer has no rows).</item>
    /// </list>
    /// </summary>
    public sealed class TemplateGoldenTests
    {
        private const ulong Builder = 0x7D74_0001;
        private const ulong Unknown = 0x0000_0000_0099_0001;

        /// <summary>The default Starter Castle piece the tests give a model (index 0, Castle Courtyard).</summary>
        private const int Piece = 0;

        private static ulong PieceGuid => EntityGuids.Starter | Piece;

        private static byte[] Wire(byte sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.TemplateBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] U64s(params ulong[] values) => values.SelectMany(BitConverter.GetBytes).ToArray();

        private static byte[] Str(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            return BitConverter.GetBytes((uint)bytes.Length).Concat(bytes).ToArray();
        }

        /// <summary>
        /// A cell section of one entry away from (0, 0, 0) {u32 n, u64 cell, u64 cell, u32 type 4, i32 length, blob}, so
        /// VoxelDataResponse sends it rebased.
        /// </summary>
        private static byte[] Cells()
        {
            ulong cell = TerrainStore.CellId(TerrainEdits.Level, 5, 6, 7);
            return BitConverter.GetBytes(1u).Concat(U64s(cell, cell)).Concat(BitConverter.GetBytes(4u))
                .Concat(BitConverter.GetBytes(6)).Concat(new byte[] { 1, 2, 3, 4, 5, 6 }).ToArray();
        }

        /// <summary>
        /// Gives the default piece <see cref="Piece"/> a model in the starter cache (every other piece none), and puts the
        /// cache back afterwards.
        /// </summary>
        private sealed class StarterPiece : IDisposable
        {
            private readonly Dictionary<int, TemplateModel> saved;

            public StarterPiece()
            {
                Dictionary<int, TemplateModel> cache = Templates.StarterModelsForTests;
                lock (cache)
                {
                    saved = new Dictionary<int, TemplateModel>(cache);
                    cache.Clear();
                    for (int i = 0; i < Templates.StarterCastleForTests.Length; i++)
                        cache[i] = null;
                    cache[Piece] = new TemplateModel
                    {
                        Id = PieceGuid, AuthorName = Templates.DesignerAuthor, Name = "Castle Courtyard",
                        SizeX = 8, SizeY = 41, SizeZ = 40, Materials = "53:2;12:5", Blocks = Cells(),
                        CreatedAt = new DateTime(2016, 6, 23, 0, 0, 0, DateTimeKind.Utc)
                    };
                }
            }

            public void Dispose()
            {
                Dictionary<int, TemplateModel> cache = Templates.StarterModelsForTests;
                lock (cache)
                {
                    cache.Clear();
                    foreach (KeyValuePair<int, TemplateModel> entry in saved)
                        cache[entry.Key] = entry.Value;
                }
            }
        }

        /// <summary>
        /// Caches the code under test fills once from the database or the game tables, which no test reset clears (they
        /// are loaded data, not run-time state): Commerce's market and gallery sets (TemplateBasicData's IsOnMarketplace
        /// loads them, here from the empty golden database) and DesignMaterials' Lumen Station bundles. Each is set to
        /// null for the test, so it loads again, and put back afterwards, so no other test sees what this one loaded.
        /// </summary>
        private sealed class LoadedCaches : IDisposable
        {
            private static readonly (Type Type, string Field)[] Fields =
            {
                (typeof(Commerce), "marketDesigns"), (typeof(Commerce), "galleryClaims"),
                (typeof(DesignMaterials), "byItem"), (typeof(DesignMaterials), "byRecipe"),
            };

            private readonly object[] saved = new object[Fields.Length];

            public LoadedCaches()
            {
                for (int i = 0; i < Fields.Length; i++)
                {
                    FieldInfo field = Field(i);
                    saved[i] = field.GetValue(null);
                    field.SetValue(null, null);
                }
            }

            private static FieldInfo Field(int i)
                => Fields[i].Type.GetField(Fields[i].Field, BindingFlags.NonPublic | BindingFlags.Static)
                    ?? throw new InvalidOperationException($"{Fields[i].Type.Name}.{Fields[i].Field} is gone: update the test.");

            public void Dispose()
            {
                for (int i = 0; i < Fields.Length; i++)
                    Field(i).SetValue(null, saved[i]);
            }
        }

        private static (FakeWorld World, IDisposable Database, StarterPiece Piece, WorldSession Session) Start()
        {
            var world = new FakeWorld(deterministic: true);
            IDisposable database = new Both(PlayerGoldenDatabase.Use(), new LoadedCaches());
            var piece = new StarterPiece();
            WorldSession builder = world.Session(Builder, "Builder");
            FakeWorld.Drain(builder);
            return (world, database, piece, builder);
        }

        /// <summary>Two disposables as one, disposed in reverse order.</summary>
        private sealed class Both : IDisposable
        {
            private readonly IDisposable first, second;
            public Both(IDisposable first, IDisposable second) => (this.first, this.second) = (first, second);
            public void Dispose()
            {
                second.Dispose();
                first.Dispose();
            }
        }

        private static void Stop((FakeWorld World, IDisposable Database, StarterPiece Piece, WorldSession Session) run)
        {
            run.Piece.Dispose();
            run.Database.Dispose();
            run.World.Dispose();
        }

        private static void Record(string file, Action<WorldSession> send, string what)
        {
            var run = Start();
            try
            {
                send(run.Session);
                Golden.MatchPackets("Packets/Template/" + file, FakeWorld.Drain(run.Session), what + " (TemplateGoldenTests).");
            }
            finally
            {
                Stop(run);
            }
        }

        [Fact]
        public void World_List_MatchesTheGolden()
            => Record("World-List", s => Templates.SendList(s.Player),
                "TemplateBase 0xF0 sub 2 EnvironmentListResponse of a character with only the default piece that has a model");

        [Fact]
        public void World_Added_MatchesTheGolden()
            => Record("World-Added", s =>
            {
                Templates.SendAdded(s.Player, Templates.FindDesign(Builder, PieceGuid));
                Templates.Save(s.Player, "  An unnamed box  ", "tag", 1, 2, 3, Cells(), new Dictionary<ushort, uint>());
            }, "TemplateBase 0xF0 sub 3 SaveTemplateResponse of a piece added and of a save refused");

        [Fact]
        public void World_Updated_MatchesTheGolden()
            => Record("World-Updated", s =>
            {
                Templates.SendUpdated(s.Player, PieceGuid);
                Templates.SendUpdated(s.Player, Unknown);
            }, "TemplateBase 0xF0 sub 0xC UpdateTemplateResponse of the piece (none for an unknown design)");

        [Fact]
        public void World_Learned_MatchesTheGolden()
            => Record("World-Learned", s =>
            {
                Templates.SendLearned(s.Player, 0x0000_0000_0044_0001, "A Learned Design");
                Templates.SendLearned(s.Player, 0, null);
            }, "TemplateBase 0xF0 sub 0x11 EnvironmentAddOwnershipResponse with a name and without");

        /// <summary>The 0x13 packet of a placed design, as the world sends it (one helper, so the move changes only it).</summary>
        private static byte[] Details(SiteTemplateInstanceModel row)
            => global::LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(
                TemplateInstances.Details(row, Templates.BasicDataOf(row.PlacedBy, row.TemplateGuid)));

        [Fact]
        public void World_Details_MatchesTheGolden()
        {
            var run = Start();
            try
            {
                double v = TerrainEdits.VoxelSize;
                var row = new SiteTemplateInstanceModel
                {
                    ZoneId = 0x7D74, SiteGuid = 9, TemplateGuid = Unknown, PlacedBy = 0x1234,
                    MinX = 0, MinY = 0, MinZ = 0, MaxX = 50 * v - 0.01, MaxY = 4 * v, MaxZ = 4 * v,
                    PlacedAt = new DateTime(2026, 10, 26, 12, 0, 0, DateTimeKind.Utc)
                };
                var placedPiece = new SiteTemplateInstanceModel
                {
                    ZoneId = 0x7D74, SiteGuid = 9, TemplateGuid = PieceGuid, PlacedBy = Builder,
                    MinX = 2 * v, MinY = 0, MinZ = 0, MaxX = 3 * v, MaxY = v, MaxZ = v,
                    PlacedAt = new DateTime(2026, 10, 27, 12, 0, 0, DateTimeKind.Utc)
                };
                Golden.MatchPackets("Packets/Template/World-Details", new List<byte[]> { Details(row), Details(placedPiece) },
                    "TemplateBase 0xF0 sub 0x13 EnvironmentInstanceDetailsResponse of an unknown design and of the piece (TemplateGoldenTests).");
            }
            finally
            {
                Stop(run);
            }
        }

        [Fact]
        public void World_Requests_MatchTheGolden()
        {
            var cases = new (string Name, byte Sub, byte[] Body)[]
            {
                ("ListRequest", 1, Array.Empty<byte>()),
                ("ListRequestTrailing", 1, new byte[] { 9, 9 }),
                ("VoxelData", 4, U64s(7, PieceGuid).Concat(new byte[] { 0 }).ToArray()),
                ("VoxelDataImages", 4, U64s(7, PieceGuid).Concat(new byte[] { 1 }).ToArray()),
                ("VoxelDataNoFlag", 4, U64s(7, PieceGuid)),
                ("VoxelDataTrailing", 4, U64s(7, PieceGuid).Concat(new byte[] { 0, 5, 5 }).ToArray()),
                ("VoxelDataUnknown", 4, U64s(7, Unknown).Concat(new byte[] { 0 }).ToArray()),
                ("VoxelDataShort", 4, U64s(7, PieceGuid).Take(15).ToArray()),
                ("DeletePiece", 6, U64s(0, PieceGuid)),
                ("DeletePieceFirst", 6, U64s(PieceGuid)),
                ("DeleteUnknown", 6, U64s(0, Unknown)),
                ("DeleteUnknownOne", 6, U64s(Unknown)),
                ("DeleteUnknownThree", 6, U64s(1, 2, 3)),
                ("DeleteShort", 6, new byte[] { 1, 2, 3 }),
                ("DeleteEmpty", 6, Array.Empty<byte>()),
                ("RenamePiece", 0xA, U64s(0, PieceGuid).Concat(Str("New name")).ToArray()),
                ("RenamePieceFirst", 0xA, U64s(PieceGuid).Concat(Str("New name")).ToArray()),
                ("RenameUnknown", 0xA, U64s(0, Unknown).Concat(Str("New name")).ToArray()),
                ("RenameNoName", 0xA, U64s(0, PieceGuid)),
                ("RenameEmpty", 0xA, Array.Empty<byte>()),
                ("DetailsUnknown", 0x12, U64s(0x7C00_0000_0000_0001)),
                ("DetailsShort", 0x12, new byte[] { 1, 2, 3, 4, 5, 6, 7 }),
                ("ExportUnknown", 0x1B, U64s(Unknown)),
                ("ExportShort", 0x1B, new byte[] { 1, 2, 3 }),
                ("MaterialsUnknown", 0x1D, U64s(Unknown)),
                ("MaterialsPiece", 0x1D, U64s(PieceGuid).Concat(new byte[] { 0xAA, 0xBB }).ToArray()),
                ("MaterialsShort", 0x1D, new byte[] { 1, 2, 3 }),
                ("PurchaseNoRows", 0x1F, U64s(PieceGuid).Concat(BitConverter.GetBytes(0u)).ToArray()),
                ("PurchaseNoOffer", 0x1F, U64s(Unknown).Concat(BitConverter.GetBytes(1u)).Concat(BitConverter.GetBytes(5u))
                    .Concat(BitConverter.GetBytes(1u)).ToArray()),
                ("PurchaseShort", 0x1F, U64s(Unknown).Concat(new byte[] { 1, 0, 0 }).ToArray()),
                ("ServerSub", 2, new byte[] { 0, 0, 0, 0 }),
                ("UnknownSub", 0x30, new byte[] { 1, 2, 3 }),
            };
            var text = new StringBuilder();
            var run = Start();
            // "Get Resources Now" (0x1D / 0x1F) prices from the Lumen Station's recipes: empty test tables, so its bundles
            // are none (built for this test, LoadedCaches). DesignMaterials reads the GameTables facade, which is null while
            // GameTableManager's table is null, so both stand in an empty table.
            GameTableManager tables = GameTableManager.Instance;
            var mappings = tables.CraftingStationRecipeMappingsForTests;
            tables.CraftingStationRecipeMappingsForTests = PlayerGoldenWorld.Table<CraftingStationRecipeMappingEntry>();
            var facade = GameTables.SnapshotForTests();
            GameTables.UseForTests(new KeyedClientTable<CraftingStationRecipeMappingsRow>(Array.Empty<CraftingStationRecipeMappingsRow>()));
            try
            {
                foreach ((string name, byte sub, byte[] body) in cases)
                {
                    FakeWorld.FeedUnchecked(run.Session, Wire(sub, body));
                    List<byte[]> sent = FakeWorld.Drain(run.Session);
                    text.Append($"{name}: {sent.Count} packet(s)\n");
                    foreach (byte[] packet in sent)
                        text.Append($"  {Convert.ToHexString(packet)}\n");
                }
            }
            finally
            {
                tables.CraftingStationRecipeMappingsForTests = mappings;
                GameTables.RestoreForTests(facade);
                Stop(run);
            }
            Golden.MatchText("Packets/Template/World-Requests", text.ToString(),
                "What the sender is sent for each TemplateBase 0xF0 request case (TemplateGoldenTests).");
        }
    }
}
