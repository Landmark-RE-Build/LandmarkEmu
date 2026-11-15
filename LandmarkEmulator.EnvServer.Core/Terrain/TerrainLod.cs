namespace LandmarkEmulator.EnvServer.Terrain
{
    /// <summary>
    /// Coarser copies of player edits. The client draws far terrain from coarser cells (level L+1 = twice the edge,
    /// half the voxel resolution) that it generates itself unless the manifest lists a server copy. The captured live
    /// manifest has layers 0 and 1 at every level from 2 to 10 and layer 2 at levels 2-4; our edits exist only at
    /// level 2, so wherever the client switched to a coarser level (moving, looking further) the original ground came
    /// back: walls appeared only up close, dug terrain floated in the air (2026-10-13). Each edited level-2 cell layer
    /// gets copies up the levels (layers 0/1 to <see cref="MaxLevel"/>, layer 2 to <see cref="MaxDigLevel"/>), built
    /// with a port of VoxelFarm's own octree simplification (<see cref="UpdateBlockLod"/>). Copies are block layers like
    /// the overlays (CellsUpdate version 0), listed in the manifest under their layer with a version that changes
    /// whenever the copy changes, so clients fetch one only when they draw it.
    /// <para>The client never builds coarse block data itself [P]: VoxelFarm::updateBlockLOD (0.695 FUN_142aadbb0) and
    /// updateBlockLODDeprecated (FUN_142aac2b0) have no call, LEA or pointer anywhere in Landmark64.exe (re/tools/refscan.py;
    /// only their exception-table entries), and ClientCellRequest (FUN_14401a660) asks for any level the manifest lists.
    /// So what a client draws past the level-2 ring is exactly what the server sends; live's server ran VoxelFarm, so the
    /// copies follow that function. Where each level is drawn (trace/0695/lod-qef.md): the scene constructor
    /// FUN_143f8aa40 picks clipmap radius preset 1 = {6, 6, 6} cells for levels 2-4 (table 0x14499d2c0, boxes FUN_142b1ced0),
    /// so level 2 reaches about 80-112 m from the camera, level 3 160-224 m, level 4 320-448 m [P].</para>
    /// <para>Built for every landscape at start, then kept up to date in the background: once a layer's edits have
    /// been quiet for <see cref="Quiet"/>, only the copies that read the changed cells are rebuilt and the players there
    /// get a manifest note per copy that came out different (21 bytes). Waiting for quiet keeps fetches away from cells
    /// being edited (a pending fetch makes the client refuse new edits).</para>
    /// </summary>
    public static partial class TerrainLod
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Serve the copies (WorldServer.json / EnvServer.json TerrainLodCopies, default on: live served them). The first
        /// version (majority vote, centred vertices) drew cubes and blank patches; the second (2026-10-13 to 2026-11-01:
        /// the corner child's state and a mass point, only where the corner child was solid) dropped the vertex of every
        /// coarse cube whose low corner was air, so smooth shapes turned to stairs past ~100 m. This one is VoxelFarm's.
        /// </summary>
        public static bool Enabled;

        /// <summary>
        /// Told which copies of a landscape's layer changed after a refresh (not after the start-up build): the zone sends
        /// its players a manifest note per copy (ZoneTerrain.LodCopiesChanged, through the Environment Server's
        /// LodCopiesChanged). Called on the refresh's background thread.
        /// </summary>
        public static Action<uint, uint, IReadOnlyList<(ulong Cell, uint Version)>> CopiesChanged;

        /// <summary>Coarsest level built for layers 0 and 1 (level 6 = 256 m cells), and for layer 2 (digging).</summary>
        public const uint MaxLevel = 6, MaxDigLevel = 4;
        private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(5);

        /// <summary>
        /// A copy's version comes from its content (<see cref="ContentVersion"/>): VersionTag | (CRC-32 of the copy's
        /// compact form &amp; <see cref="VersionMask"/>). Copies live only in memory and are all rebuilt at every start
        /// (<see cref="BuildAll"/>), and since the VoxelFarm port a copy also reads the cells next to its children
        /// (<see cref="Readers"/>). A version made from the children's versions (their sum | 0x20000000, the corner /
        /// mass-point rule) could therefore come back after a restart for different content: a client that cached the
        /// copy before a neighbour's edit was told "up to date" (TerrainHandler.Answer) and kept the old shape. With the
        /// content's CRC the same number means the same bytes after any restart (the client's own layer versions are a CRC
        /// too, FUN_142ac1800). Range: bit 30 set, bits 29 and 31 clear. Every version of the 0x20000000 rule had bit 29
        /// set (an OR of a second bit would not do: a sum with bits 29 and 30 set gives the same number under both), so
        /// every client fetches each copy once more. 0 ("none") and the client's 0x7fffffff (trace/systems/terrain.md)
        /// are outside the range.
        /// </summary>
        private const uint VersionTag = 0x40000000, VersionMask = 0x1FFFFFFF;

        /// <summary>
        /// The version of a copy whose compact form is <paramref name="saved"/>, replacing a copy at
        /// <paramref name="previous"/> (0 if none). A CRC equal to the previous version (different bytes, about 1 in
        /// 2^29) flips bit 0, so a client holding the old copy still fetches the new one.
        /// </summary>
        internal static uint ContentVersion(byte[] saved, uint previous)
        {
            uint version = VersionTag | (ClientLayerCodec.Crc32(saved, saved.Length) & VersionMask);
            return version == previous ? version ^ 1 : version;
        }

        private class Copy
        {
            public byte[] Blob;      // CellsUpdate layer blob
            public byte[] Saved;     // BlockData.Save form, to rebuild the level above
            public uint Version;
            /// <summary>
            /// No voxels left (kept so the client gets an empty layer that puts the generated ground back). The level
            /// above reads it as missing, as after a restart, where no empty copy is built.
            /// </summary>
            public bool Empty;
        }

        private static readonly object sync = new();
        /// <summary>Per (landscape, layer): coarse cell id → copy.</summary>
        private static readonly Dictionary<(uint Zone, uint Layer), Dictionary<ulong, Copy>> cells = new();
        /// <summary>Per (landscape, layer): the level-2 versions the copies were built from.</summary>
        private static readonly Dictionary<(uint Zone, uint Layer), Dictionary<ulong, uint>> built = new();
        /// <summary>Per (landscape, layer): the level-2 versions at the last check, and when they last moved.</summary>
        private static readonly Dictionary<(uint Zone, uint Layer), (Dictionary<ulong, uint> Versions, DateTime Moved)> lastLook = new();
        private static DateTime nextCheck = DateTime.MinValue;
        private static Task running;

        /// <summary>
        /// <see cref="TerrainEdits.ChangeStamp"/> at the last look, and whether a layer still had changes not built yet
        /// (waiting for <see cref="Quiet"/>, or a refresh in progress). With neither, nothing can have changed and the look
        /// is skipped: until 2026-10-24 every look copied every cell's version (TerrainEdits.Versions) every 5 s.
        /// </summary>
        private static long lookedAtStamp = -1;
        private static bool pending;

        private static uint TopLevel(uint layer) => layer == TerrainEdits.DigLayer ? MaxDigLevel : MaxLevel;

        private static Dictionary<ulong, Copy> Of(uint zone, uint layer)
        {
            if (!cells.TryGetValue((zone, layer), out var store))
                cells[(zone, layer)] = store = new();
            return store;
        }

        public static bool Has(ulong id, uint zone)
        {
            if (!Enabled)
                return false;
            lock (sync)
                for (uint layer = 0; layer < TerrainEdits.LayerCount; layer++)
                    if (Of(zone, layer).ContainsKey(id))
                        return true;
            return false;
        }

        public static uint VersionOf(ulong id, uint zone, uint layer)
        {
            if (!Enabled)
                return 0;
            lock (sync)
                return Of(zone, layer).TryGetValue(id, out Copy copy) ? copy.Version : 0;
        }

        private static readonly Lazy<byte[]> EmptyBlob = new(() => new BlockData().ToLayerBlob());
        private static readonly Lazy<byte[]> EmptySaved = new(() => new BlockData().Save(System.IO.Compression.CompressionLevel.Fastest));

        /// <summary>CellsUpdate for a coarse cell: every layer (empty where there is no copy), or null if none.</summary>
        public static byte[] BuildUpdate(ulong id, uint zone)
        {
            if (!Enabled)
                return null;
            var layers = new List<(uint Layer, uint Version, byte[] Blob)>();
            bool any = false;
            lock (sync)
                for (uint layer = 0; layer < TerrainEdits.LayerCount; layer++)
                    if (Of(zone, layer).TryGetValue(id, out Copy copy))
                    {
                        layers.Add((layer, copy.Version, copy.Blob));
                        any = true;
                    }
                    else
                        layers.Add((layer, 0, EmptyBlob.Value));
            return any ? TerrainStore.BuildBlocksUpdate(id, layers) : null;
        }

        /// <summary>Manifest entries of the coarse copies of one layer on a landscape.</summary>
        public static List<(ulong Cell, uint Version)> Entries(uint zone, uint layer)
        {
            if (!Enabled)
                return new();
            lock (sync)
                return Of(zone, layer).Select(c => (c.Key, c.Value.Version)).ToList();
        }

        public static ulong Parent(ulong id)
        {
            (uint level, uint x, uint y, uint z) = TerrainStore.Decode(id);
            return TerrainStore.CellId(level + 1, x >> 1, y >> 1, z >> 1);
        }

        /// <summary>
        /// Threads one refresh builds on (dedicated, below-normal priority, so the thread pool and the zone ticks are not
        /// held up): a quarter of the cores, 1 to 4. The start-up build of a landscape with ~24,000 stamped cells takes
        /// about a minute of CPU (trace/0695/lod-qef.md "Cost").
        /// </summary>
        public static int Workers = Math.Clamp(Environment.ProcessorCount / 4, 1, 4);

        /// <summary>g / 40 and g % 40 for a grid voxel coordinate g in 0 .. 159.</summary>
        private static readonly int[] CellOf40 = Enumerable.Range(0, 160).Select(g => g / 40).ToArray();
        private static readonly int[] LocalOf40 = Enumerable.Range(0, 160).Select(g => g % 40).ToArray();

        /// <summary>Edge corners of a cube (from, to), x y z, client table 0x144a60170 (12 × 6 ints) [P bytes read].</summary>
        private static readonly int[] EdgeTable =
        {
            0, 0, 0, 1, 0, 0,   1, 0, 0, 1, 0, 1,   0, 0, 1, 1, 0, 1,   0, 0, 0, 0, 0, 1,
            0, 1, 0, 1, 1, 0,   1, 1, 0, 1, 1, 1,   0, 1, 1, 1, 1, 1,   0, 1, 0, 0, 1, 1,
            0, 0, 0, 0, 1, 0,   1, 0, 0, 1, 1, 0,   1, 0, 1, 1, 1, 1,   0, 0, 1, 0, 1, 1,
        };

        /// <summary><see cref="EdgeTable"/>'s two ends as corner numbers x | y &lt;&lt; 1 | z &lt;&lt; 2.</summary>
        private static readonly int[] EdgeCorners = Enumerable.Range(0, 24)
            .Select(j => EdgeTable[j * 3] | EdgeTable[j * 3 + 1] << 1 | EdgeTable[j * 3 + 2] << 2).ToArray();

        /// <summary>
        /// The other three cubes around each edge (the cube itself is the fourth), x y z, client table 0x144a5ffc0
        /// (12 × 3 × 3 ints) [P bytes read].
        /// </summary>
        private static readonly int[] EdgeCubes =
        {
            0, 0, -1,  0, -1, -1,  0, -1, 0,      1, 0, 0,  1, -1, 0,  0, -1, 0,
            0, -1, 0,  0, -1, 1,  0, 0, 1,        0, -1, 0,  -1, -1, 0,  -1, 0, 0,
            0, 1, 0,  0, 1, -1,  0, 0, -1,        0, 1, 0,  1, 1, 0,  1, 0, 0,
            0, 0, 1,  0, 1, 1,  0, 1, 0,          -1, 0, 0,  -1, 1, 0,  0, 1, 0,
            -1, 0, 0,  -1, 0, -1,  0, 0, -1,      0, 0, -1,  1, 0, -1,  1, 0, 0,
            1, 0, 0,  1, 0, 1,  0, 0, 1,          0, 0, 1,  -1, 0, 1,  -1, 0, 0,
        };
    }
}
