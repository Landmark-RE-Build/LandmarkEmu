// VoxelConstructionGoldenTests.cs: the send-site goldens of VoxelConstructionBase 0xF4 (u8 sub), recorded on the code
// before the family's server-to-client packets got their models (Phase 4 lane L7, commit A of the per-family recipe,
// docs/packets/recipe.md), and the family class's routing since the legacy ConstructionRequest was retired (wave D1).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// VoxelConstructionBase 0xF4 (u8 sub) of Game/Construction/Building, BuildingClipboard and Game/Terrain/ZoneTerrain,
    /// as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/VoxelConstruction/World-Observed.hex</c>: ResponseObserved (0xA) {u32 operation, 8 × f64
    ///     box, 3 × u32 direction, bool stamp} to a viewer, a placement with the Stamp effect and a delete without
    ///     (Building.SendObserved);</item>
    ///   <item><c>World-UndoRefused.hex</c>: Response (7) {u32 request type, u32 result, bool} for an undo and a redo the
    ///     server refuses (a remembered prop move whose prop is gone; ClientUndoRedoRequest 3), with the UndoStackChange
    ///     (ToolBase 0x117) that follows;</item>
    ///   <item><c>World-ApplyDiff-&lt;case&gt;.hex</c>: an ApplyDiffRequest (1) the server cannot read: Response Failed, and for
    ///     the cells read so far the TerrainCell ClientCellUpdateResponse and the server's copy of the cell (a fresh
    ///     in-process terrain service, <see cref="ConstructionTerrain"/>);</item>
    ///   <item><c>World-Ownership-&lt;case&gt;.hex</c>: the Voxel Vision answers to ClientOwnershipRequest (4) {u32 n × (u64
    ///     cell, u32 version)}: OwnershipUpToDateResponse (0x16) {u32 n × u64} and OwnershipDataResponse (0x17) of a cell
    ///     nobody built in, from the empty character database;</item>
    ///   <item><c>World-ClipboardData-&lt;case&gt;.hex</c>: ClipboardData (6) after a Copy (ClientSelectionAreaRequest 2):
    ///     no voxels, one block, two blocks.</item>
    /// </list>
    /// </summary>
    public sealed class VoxelConstructionGoldenTests
    {
        private const ulong Builder = 0x7D73_0001, Viewer = 0x7D73_0002;
        private static readonly ulong Cell = TerrainStore.CellId(TerrainEdits.Level, 3000, 1000, 3000);

        private static byte[] Wire(byte sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.VoxelConstructionBase, new[] { sub }.Concat(body).ToArray());

        [Fact]
        public void World_Observed_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession viewer = world.Session(Viewer, "Viewer");
            FakeWorld.Drain(viewer);
            Building.SendObserved(new[] { viewer.Player }, Building.ObservedPlacement, (10.5, 20.25, 30), (14.5, 24.25, 34), stamp: true);
            Building.SendObserved(new[] { viewer.Player }, Building.ObservedDelete, (-8, 0, 8), (-4, 4, 12), stamp: false);
            Golden.MatchPackets("Packets/VoxelConstruction/World-Observed", FakeWorld.Drain(viewer),
                "VoxelConstructionBase 0xF4 sub 0xA ResponseObserved, a Stamp placement and a delete (VoxelConstructionGoldenTests).");
        }

        [Fact]
        public void World_UndoRefused_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession builder = world.Session(Builder, "Builder");
            var before = new Props.Transform(new Vector4(1, 2, 3, 1), new Vector4(0, 0, 0, 1), Vector4.One);
            var after = new Props.Transform(new Vector4(4, 5, 6, 1), new Vector4(0, 0, 0, 1), Vector4.One);
            Building.RememberPropMove(builder.Player, new object(), 0x7D7F_0011, before, after);
            FakeWorld.Drain(builder);
            FakeWorld.FeedUnchecked(builder, Wire(3, BitConverter.GetBytes(0u)));
            FakeWorld.FeedUnchecked(builder, Wire(3, BitConverter.GetBytes(1u)));
            Golden.MatchPackets("Packets/VoxelConstruction/World-UndoRefused", FakeWorld.Drain(builder),
                "VoxelConstructionBase 0xF4 sub 7 Response to a refused undo and redo, with the UndoStackChange after each (VoxelConstructionGoldenTests).");
        }

        public static IEnumerable<object[]> ApplyDiffCases => new[] { "Empty", "NoCount", "BadBlob" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(ApplyDiffCases))]
        public void World_ApplyDiffUnreadable_MatchesTheGolden(string name)
        {
            byte[] body = name switch
            {
                "Empty" => Array.Empty<byte>(),
                "NoCount" => new byte[25],
                "BadBlob" => global::LandmarkEmulator.Tests.Support.Wire.Write(w =>
                {
                    w.WriteBytes(new byte[25]);
                    w.Write(1u);                 // one cell
                    w.Write(Cell);
                    w.Write(Cell);
                    w.Write(4u);                 // entry type
                    w.Write(6u);                 // blob length
                    w.WriteBytes(new byte[] { 1, 2, 3, 4, 5, 6 });
                }),
                _ => throw new ArgumentException(name),
            };
            using var world = new FakeWorld(deterministic: true);
            using IDisposable terrain = ConstructionTerrain.Use();
            WorldSession builder = ConstructionTerrain.Session(world, Builder, "Builder");
            FakeWorld.Drain(builder);
            FakeWorld.FeedUnchecked(builder, Wire(1, body));
            Golden.MatchPackets($"Packets/VoxelConstruction/World-ApplyDiff-{name}", FakeWorld.Drain(builder),
                $"What the builder is sent for an unreadable VoxelConstructionBase 0xF4 sub 1 ApplyDiffRequest, case {name} (VoxelConstructionGoldenTests).");
        }

        public static IEnumerable<object[]> OwnershipCases => new[] { "None", "OneCell", "OneCellVersion", "TwoCells", "Short" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(OwnershipCases))]
        public void World_Ownership_MatchesTheGolden(string name)
        {
            ulong other = TerrainStore.CellId(TerrainEdits.Level, 3001, 1000, 3000);
            byte[] Request(params (ulong Cell, uint Version)[] cells) => global::LandmarkEmulator.Tests.Support.Wire.Write(w =>
            {
                w.Write((uint)cells.Length);
                foreach ((ulong cell, uint version) in cells)
                {
                    w.Write(cell);
                    w.Write(version);
                }
            });
            byte[] body = name switch
            {
                "None" => Request(),
                "OneCell" => Request((Cell, 0u)),
                "OneCellVersion" => Request((Cell, 7u)),
                "TwoCells" => Request((Cell, 0u), (other, 3u)),
                "Short" => Request((Cell, 0u)).Take(10).ToArray(),
                _ => throw new ArgumentException(name),
            };
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            using IDisposable terrain = ConstructionTerrain.Use();
            WorldSession builder = ConstructionTerrain.Session(world, Builder, "Builder");
            FakeWorld.Drain(builder);
            FakeWorld.FeedUnchecked(builder, Wire(4, body));
            Golden.MatchPackets($"Packets/VoxelConstruction/World-Ownership-{name}", FakeWorld.Drain(builder),
                $"The Voxel Vision answer to VoxelConstructionBase 0xF4 sub 4 ClientOwnershipRequest, case {name} (VoxelConstructionGoldenTests).");
        }

        /// <summary>A packed cell with one solid voxel (changed mask + format-2 block) of <paramref name="material"/>.</summary>
        private static byte[] PackedCell(int voxel, ushort material)
        {
            var blocks = new BlockData();
            var changed = new byte[BlockData.Count / 8];
            changed[voxel >> 3] |= (byte)(0x80 >> (voxel & 7));
            blocks.Flags[voxel] = 3;
            blocks.Materials[voxel] = material;
            blocks.Offsets[voxel * 3] = blocks.Offsets[voxel * 3 + 1] = blocks.Offsets[voxel * 3 + 2] = BlockData.CentreOffset;
            return TerrainStore.Pack(changed.Concat(blocks.Serialize()).ToArray());
        }

        /// <summary>
        /// A ClientSelectionAreaRequest (2) Copy of a 4 x 3 x 2 box at (10, 5, 20) in <see cref="Cell"/> listing no cells,
        /// with the given block list entries {u64 key, u64, u32 type, u32 length, blob, u32 more for types 2 / 3}.
        /// </summary>
        private static byte[] CopyBody(params (uint Type, byte[] Blob)[] blocks)
            => global::LandmarkEmulator.Tests.Support.Wire.Write(w =>
            {
                w.Write((byte)0xFF);
                w.Write(Building.CopyAction);
                w.Write(Cell);
                foreach (uint a in new uint[] { 10, 5, 20, 4, 3, 2 }) w.Write(a);
                w.Write(0u);                                        // props (the client sends none)
                for (int i = 0; i < 16; i++)
                    w.Write(i % 5 == 0 ? 1 : 0);                    // identity
                w.Write(0u);                                        // material map
                w.Write(0ul);                                       // design guid
                w.Write("");
                w.Write(0ul);                                       // claim guid
                w.Write(0u);                                        // cells
                w.Write((uint)blocks.Length);
                foreach ((uint type, byte[] blob) in blocks)
                {
                    w.Write(Cell);
                    w.Write(Cell);
                    w.Write(type);
                    w.Write((uint)blob.Length);
                    w.WriteBytes(blob);
                    if (type is 2 or 3)
                        w.Write(0x33u);
                }
                w.Write(1u);                                        // paste mode
                w.Write((byte)0);                                   // remove voxels
                w.Write("");
                w.Write((byte)0);
            });

        public static IEnumerable<object[]> ClipboardCases => new[] { "Empty", "OneBlock", "TwoBlocks" }.Select(c => new object[] { c });

        /// <summary>
        /// ClipboardData (6) {u32 n x PropData, u32 n x (u16 material, u32 count), the request's block list, 3 x u32 size,
        /// u32, bool} after a Copy (BuildingClipboard.Copy), with the Response (7) before it: a box with no voxels, one
        /// block, and two (one of type 2, which carries one more u32).
        /// </summary>
        [Theory]
        [MemberData(nameof(ClipboardCases))]
        public void World_ClipboardData_MatchesTheGolden(string name)
        {
            byte[] body = name switch
            {
                "Empty" => CopyBody(),
                "OneBlock" => CopyBody((4u, PackedCell(TerrainEdits.VoxelIndex(1, 1, 1), 53))),
                "TwoBlocks" => CopyBody((4u, PackedCell(TerrainEdits.VoxelIndex(1, 1, 1), 53)), (2u, PackedCell(TerrainEdits.VoxelIndex(2, 1, 1), 12))),
                _ => throw new ArgumentException(name),
            };
            using var world = new FakeWorld(deterministic: true);
            using IDisposable terrain = ConstructionTerrain.Use();
            WorldSession builder = ConstructionTerrain.Session(world, Builder, "Builder");
            FakeWorld.Drain(builder);
            FakeWorld.FeedUnchecked(builder, Wire(Building.AddTemporaryBlockSub, body));
            Golden.MatchPackets("Packets/VoxelConstruction/World-ClipboardData-" + name, FakeWorld.Drain(builder),
                "VoxelConstructionBase 0xF4 sub 6 ClipboardData after a Copy, " + name + " (VoxelConstructionGoldenTests).");
        }

        /// <summary>
        /// A sub without a client model (here ClipboardData 6, which only the server sends) goes to the family's fallback,
        /// VoxelConstructionHandler.Other (counted as unanswered and logged, as the retired legacy ConstructionRequest
        /// handler did), and nothing is sent.
        /// </summary>
        [Fact]
        public void AnUnknownSub_GoesToTheFamilysFallback()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession builder = world.Session(Builder, "Builder");
            byte[] wire = Wire(6, new byte[8]);
            Assert.Equal(ZoneDispatchOutcome.Fallback, ZoneMessageManager.Instance.Dispatcher.Decode(builder, wire, Direction.ToServer).Outcome);
            FakeWorld.Feed(builder, wire);
            Assert.Empty(FakeWorld.Drain(builder));
        }

        /// <summary>
        /// An undo or redo with its u32 action is ClientUndoRedoRequest's (sub 3), never the fallback's: the legacy
        /// handler's undo branch had nothing left to take when the family class replaced it (the dev command's undo calls
        /// Building.UndoRedo itself).
        /// </summary>
        [Fact]
        public void AnUndoWithItsAction_IsTheModels()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession builder = world.Session(Builder, "Builder");
            foreach (uint action in new[] { 0u, 1u })
            {
                ZoneDispatch<WorldSession> dispatch = ZoneMessageManager.Instance.Dispatcher.Decode(builder, Wire(Building.UndoRedoSub, BitConverter.GetBytes(action)), Direction.ToServer);
                Assert.Equal(ZoneDispatchOutcome.Message, dispatch.Outcome);
                Assert.Equal(action, Assert.IsType<VoxelConstructionClientUndoRedoRequest>(dispatch.Message).Action);
            }
        }
    }
}
