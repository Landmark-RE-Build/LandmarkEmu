// VoxelConstructionRequestGoldenTests.cs: what the builder is sent for the client's VoxelConstructionBase 0xF4 requests
// (ApplyDiff 1, ClientSelectionArea 2, OffGridPasteClient 5), recorded on the code before those requests got their
// models (Phase 4 lane L7, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The client-to-server subs of VoxelConstructionBase 0xF4 fed through the receive path, with what the builder is
    /// sent recorded as whole wire packets (Golden/Packets/VoxelConstruction/World-Request-&lt;sub&gt;-&lt;case&gt;.hex):
    /// <list type="bullet">
    ///   <item>ApplyDiffRequest (1) {u8, 24 bytes, u32 n × (u64 key, u64 cell, u32 type, u32 length, blob, u32 for types 2
    ///     and 3), then the trailer: u64 aim cell, 3 × i32 aim, 3 × i32 size, u32 n × (u16 material, i32 count), u64,
    ///     u32 n × (u64 cell, u32 base, u32 new), u32 kind}: a placed voxel outside any site and on the builder's own, the
    ///     same with the trailer, an air voxel, a heal (mask only), two cells whose second blob does not unpack;</item>
    ///   <item>ClientSelectionAreaRequest (2): a paste with no clipboard, a paste after a copy, a cut whose block list
    ///     ends early;</item>
    ///   <item>OffGridPasteClientRequest (5) (BuildingOffGridPaste.cs layout): an empty body, no clipboard, a trailing
    ///     byte, a copy pasted with a zero transform, a copy pasted with the identity.</item>
    /// </list>
    /// Each case runs on a landscape of its own (<see cref="ZoneOf"/>); every case but ApplyDiff "NoSite" gives the builder a
    /// build site of their own around the two test cells (open land grants no build permission). The player holds no
    /// materials, so a placement is refused for them. The cells the cases write are cleared after each.
    /// </summary>
    public sealed class VoxelConstructionRequestGoldenTests
    {
        private const ulong Builder = 0x7D73_0001;
        private const ushort Stone = 53;
        private static readonly ulong Cell = TerrainStore.CellId(TerrainEdits.Level, 3000, 1000, 3000);
        private static readonly ulong Other = TerrainStore.CellId(TerrainEdits.Level, 3001, 1000, 3000);

        private static byte[] Wire(byte sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.VoxelConstructionBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] Write(Action<GamePacketWriter> write) => global::LandmarkEmulator.Tests.Support.Wire.Write(write);

        /// <summary>
        /// Feeds the requests in order on a fresh world and records what the builder is sent. With
        /// <paramref name="site"/> the builder owns a build site around both test cells (the claims list is put back after).
        /// </summary>
        private static void Record(string name, string what, bool site, params (byte Sub, byte[] Body)[] requests)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            using IDisposable terrain = ConstructionTerrain.Use();
            uint zone = ZoneOf(name);
            var claims = (List<ClaimModel>)Private.Field(typeof(Claims), "claims");
            List<ClaimModel> saved;
            lock (Private.Field(typeof(Claims), "sync"))
                saved = claims.ToList();
            try
            {
                if (site)
                {
                    (double ox, double oy, double oz) = TerrainStore.CellOrigin(Cell);
                    double size = TerrainEdits.CellSize;
                    lock (Private.Field(typeof(Claims), "sync"))
                        claims.Add(new ClaimModel
                        {
                            Id = 0x7D73_5175, ZoneId = zone, OwnerGuid = Builder,
                            MinX = ox - 10, MinY = oy - 10, MinZ = oz - 10, MaxX = ox + 2 * size + 10, MaxY = oy + size + 10, MaxZ = oz + size + 10,
                        });
                }
                WorldSession builder = ConstructionTerrain.Session(world, Builder, "Builder");
                builder.CharacterForTests.ZoneId = zone;
                FakeWorld.Drain(builder);
                foreach ((byte sub, byte[] body) in requests)
                    FakeWorld.FeedUnchecked(builder, Wire(sub, body));
                Golden.MatchPackets("Packets/VoxelConstruction/World-Request-" + name, FakeWorld.Drain(builder),
                    what + " (VoxelConstructionRequestGoldenTests).");
            }
            finally
            {
                lock (Private.Field(typeof(Claims), "sync"))
                {
                    claims.Clear();
                    claims.AddRange(saved);
                }
                foreach (ulong cell in new[] { Cell, Other })
                {
                    TerrainEdits.ClearCell(cell, zone);
                    VoxelOwnership.ClearCell(zone, cell);
                }
            }
        }

        /// <summary>
        /// Each case's own landscape (0x7D7410 on), so an edit's leftovers (layer versions, the manifest, voxel owners)
        /// reach neither another case nor the other L7 goldens on <see cref="ConstructionTerrain.Zone"/>, in any order.
        /// </summary>
        private static uint ZoneOf(string name)
        {
            string[] all = ApplyDiffCases.Select(c => "ApplyDiff-" + c[0]).Concat(SelectionCases.Select(c => "Selection-" + c[0]))
                .Concat(OffGridCases.Select(c => "OffGrid-" + c[0])).ToArray();
            int index = Array.IndexOf(all, name);
            return index < 0 ? throw new ArgumentException(name) : 0x7D7410u + (uint)index;
        }

        // ---- ApplyDiffRequest (1) ---------------------------------------------------------------------------------------

        /// <summary>A cell's edit blob: the changed mask and (unless <paramref name="maskOnly"/>) the cell, packed.</summary>
        private static byte[] EditBlob(int voxel, byte flags, ushort material, bool maskOnly = false)
        {
            var changed = new byte[BlockData.Count / 8];
            changed[voxel >> 3] |= (byte)(0x80 >> (voxel & 7));
            if (maskOnly)
                return TerrainStore.Pack(changed);
            var blocks = new BlockData();
            blocks.Flags[voxel] = flags;
            blocks.Materials[voxel] = material;
            blocks.Offsets[voxel * 3] = blocks.Offsets[voxel * 3 + 1] = blocks.Offsets[voxel * 3 + 2] = BlockData.CentreOffset;
            return TerrainStore.Pack(changed.Concat(blocks.Serialize()).ToArray());
        }

        private static byte[] ApplyDiff(IEnumerable<(ulong Cell, uint Type, byte[] Blob)> cells, bool trailer)
            => Write(w =>
            {
                w.WriteBytes(new byte[25]);
                var list = cells.ToList();
                w.Write((uint)list.Count);
                foreach ((ulong cell, uint type, byte[] blob) in list)
                {
                    w.Write(cell);
                    w.Write(cell);
                    w.Write(type);
                    w.Write((uint)blob.Length);
                    w.WriteBytes(blob);
                    if (type is 2 or 3)
                        w.Write(0x44u);
                }
                if (!trailer)
                    return;
                w.Write(Cell);                                        // aim cell
                foreach (int a in new[] { 1, 1, 1, 1, 1, 1 }) w.Write(a); // aim, size
                w.Write(1u);                                          // the client's own material count
                w.WriteUShort(Stone);
                w.Write(1);
                w.Write(0ul);
                w.Write(1u);                                          // cell versions
                w.Write(Cell);
                w.Write(0u);
                w.Write(1u);
                w.Write(3u);                                          // kind: a sculpting brush
            });

        public static IEnumerable<object[]> ApplyDiffCases => new[] { "NoSite", "Place", "PlaceTrailer", "Air", "Heal", "SecondBad" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(ApplyDiffCases))]
        public void World_ApplyDiff_MatchesTheGolden(string name)
        {
            int voxel = TerrainEdits.VoxelIndex(1, 1, 1);
            byte[] body = name switch
            {
                "NoSite" or "Place" => ApplyDiff(new[] { (Cell, 4u, EditBlob(voxel, 3, Stone)) }, trailer: false),
                "PlaceTrailer" => ApplyDiff(new[] { (Cell, 4u, EditBlob(voxel, 3, Stone)) }, trailer: true),
                "Air" => ApplyDiff(new[] { (Cell, 4u, EditBlob(voxel, 1, 0)) }, trailer: true),
                "Heal" => ApplyDiff(new[] { (Cell, 4u, EditBlob(voxel, 0, 0, maskOnly: true)) }, trailer: true),
                "SecondBad" => ApplyDiff(new[] { (Cell, 2u, EditBlob(voxel, 1, 0)), (Other, 4u, new byte[] { 0xA1, 0xB2, 0xC3, 0xD4, 0, 0, 0, 9, 1, 2 }) },
                    trailer: true),
                _ => throw new ArgumentException(name),
            };
            Record("ApplyDiff-" + name, "What the builder is sent for VoxelConstructionBase 0xF4 sub 1 ApplyDiffRequest, case " + name,
                name != "NoSite", (Building.ApplyDiffSub, body));
        }

        // ---- ClientSelectionAreaRequest (2) -------------------------------------------------------------------------

        /// <summary>A selection request of a 4 x 3 x 2 box at (10, 5, 20) in <see cref="Cell"/> (SweepFixtures' layout).</summary>
        private static byte[] Selection(uint action, ulong[] cells, (uint Type, byte[] Blob)[] blocks, bool cutShort = false)
            => Write(w =>
            {
                w.Write((byte)0xFF);
                w.Write(action);
                w.Write(Cell);
                foreach (uint a in new uint[] { 10, 5, 20, 4, 3, 2 }) w.Write(a);
                w.Write(0u);                                        // props
                for (int i = 0; i < 16; i++)
                    w.Write(i % 5 == 0 ? 1 : 0);                    // identity
                w.Write(0u);                                        // material map
                w.Write(0ul);                                       // design guid
                w.Write("");
                w.Write(0ul);                                       // claim guid
                w.Write((uint)cells.Length);
                foreach (ulong cell in cells)
                {
                    w.Write(cell);
                    w.Write(0u);
                    w.Write(0u);
                }
                w.Write((uint)blocks.Length);
                if (cutShort)
                    return;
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

        private static byte[] CopyOneBlock()
            => Selection(Building.CopyAction, Array.Empty<ulong>(), new[] { (4u, EditBlob(TerrainEdits.VoxelIndex(1, 1, 1), 3, Stone)) });

        public static IEnumerable<object[]> SelectionCases => new[] { "PasteNoClipboard", "PasteAfterCopy", "CutShort" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(SelectionCases))]
        public void World_Selection_MatchesTheGolden(string name)
        {
            byte[] paste = Selection(Building.PasteAction, new[] { Cell }, Array.Empty<(uint, byte[])>());
            (byte, byte[])[] requests = name switch
            {
                "PasteNoClipboard" => new[] { (Building.AddTemporaryBlockSub, paste) },
                "PasteAfterCopy" => new[] { (Building.AddTemporaryBlockSub, CopyOneBlock()), (Building.AddTemporaryBlockSub, paste) },
                "CutShort" => new[] { (Building.AddTemporaryBlockSub, Selection(Building.CutAction, new[] { Cell }, new[] { (4u, new byte[8]) }, cutShort: true)) },
                _ => throw new ArgumentException(name),
            };
            Record("Selection-" + name, "What the builder is sent for VoxelConstructionBase 0xF4 sub 2 ClientSelectionAreaRequest, case " + name,
                true, requests);
        }

        // ---- OffGridPasteClientRequest (5) --------------------------------------------------------------------------

        private static byte[] OffGrid(float[] transform, ulong design = 0, bool trailing = false)
            => Write(w =>
            {
                (double ox, double oy, double oz) = TerrainStore.CellOrigin(Cell);
                double v = TerrainEdits.VoxelSize;
                w.Write((byte)0xFF);                                // layer
                w.Write(ox + 10 * v);
                w.Write(oy + 5 * v);
                w.Write(oz + 20 * v);
                foreach (float f in transform) w.Write(f);
                w.Write(1u);                                        // paste mode
                w.Write((byte)0);                                   // remove voxels
                w.WriteBytes(new byte[3]);
                w.Write(0u);                                        // props
                w.Write(design);
                w.Write(1u);                                        // cells
                w.Write(Cell);
                w.Write(0u);
                w.Write(0u);
                w.Write(0u);                                        // material map
                w.Write(Cell);                                      // area
                foreach (uint a in new uint[] { 10, 5, 20, 4, 3, 2 }) w.Write(a);
                w.Write((byte)0);
                if (trailing)
                    w.Write((byte)7);
            });

        private static readonly float[] Identity = Enumerable.Range(0, 16).Select(i => i % 5 == 0 ? 1f : 0f).ToArray();

        public static IEnumerable<object[]> OffGridCases => new[] { "Empty", "NoClipboard", "Trailing", "UnknownDesign", "ZeroTransform", "AfterCopy" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(OffGridCases))]
        public void World_OffGridPaste_MatchesTheGolden(string name)
        {
            (byte, byte[])[] requests = name switch
            {
                "Empty" => new[] { (Building.OffGridPasteSub, Array.Empty<byte>()) },
                "NoClipboard" => new[] { (Building.OffGridPasteSub, OffGrid(Identity)) },
                "Trailing" => new[] { (Building.OffGridPasteSub, OffGrid(Identity, trailing: true)) },
                "UnknownDesign" => new[] { (Building.OffGridPasteSub, OffGrid(Identity, design: 0x7D73_DE51)) },
                "ZeroTransform" => new[] { (Building.AddTemporaryBlockSub, CopyOneBlock()), (Building.OffGridPasteSub, OffGrid(new float[16])) },
                "AfterCopy" => new[] { (Building.AddTemporaryBlockSub, CopyOneBlock()), (Building.OffGridPasteSub, OffGrid(Identity)) },
                _ => throw new ArgumentException(name),
            };
            Record("OffGrid-" + name, "What the builder is sent for VoxelConstructionBase 0xF4 sub 5 OffGridPasteClientRequest, case " + name,
                true, requests);
        }
    }
}
