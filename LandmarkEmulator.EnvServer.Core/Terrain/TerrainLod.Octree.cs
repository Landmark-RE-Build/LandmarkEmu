// TerrainLod.Octree.cs: part of the partial class TerrainLod (main file: TerrainLod.cs).
//
// Cell addressing between levels: the parent of a cell, its children, the copies that read a cell (VoxelFarm's LOD rule
// looks into the neighbours), Morton order for the work chunks, the per-worker block cache and the 4 x 4 x 4 child grid
// a parent is built from (plus the single-child form for tests).

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainLod
    {
        /// <summary>
        /// The parents whose copy reads cell <paramref name="id"/>: a parent P reads its 2 × 2 × 2 children and the child
        /// cells next to them (cells 2P − 1 .. 2P + 2 per axis, <see cref="Grid(ulong, Func{ulong, BlockData})"/>), so a
        /// cell c is read by the parents of c − 1, c and c + 1 per axis (2 parents per axis, 8 in all). The corner /
        /// mass-point rule read only the children.
        /// </summary>
        private static IEnumerable<ulong> Readers(ulong id)
        {
            (uint level, uint x, uint y, uint z) = TerrainStore.Decode(id);
            var seen = new HashSet<ulong>();
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        long nx = x + dx, ny = y + dy, nz = z + dz;
                        if (nx < 0 || ny < 0 || nz < 0)
                            continue;
                        ulong parent = TerrainStore.CellId(level + 1, (uint)nx >> 1, (uint)ny >> 1, (uint)nz >> 1);
                        if (seen.Add(parent))
                            yield return parent;
                    }
        }

        private static IEnumerable<ulong> Children(ulong id)
        {
            (uint level, uint x, uint y, uint z) = TerrainStore.Decode(id);
            for (uint d = 0; d < 8; d++)
                yield return TerrainStore.CellId(level - 1, x * 2 + (d & 1), y * 2 + (d >> 1 & 1), z * 2 + (d >> 2));
        }

        /// <summary>Interleaved bits of a cell's x, y, z (a Z-order curve), for the build order.</summary>
        private static ulong Morton(ulong id)
        {
            (_, uint x, uint y, uint z) = TerrainStore.Decode(id);
            ulong key = 0;
            for (int bit = 0; bit < 20; bit++)
                key |= ((ulong)(x >> bit & 1) << (3 * bit + 2)) | ((ulong)(z >> bit & 1) << (3 * bit + 1)) | ((ulong)(y >> bit & 1) << (3 * bit));
            return key;
        }

        /// <summary>
        /// A worker's child-level cells, the most recently used kept (<see cref="Capacity"/> × 384 KB, about 27 MB per worker
        /// while a refresh runs). The block of the cell dropped is reused for the next one read, so a refresh allocates its
        /// blocks once instead of 384 KB per cell read (a first version without reuse peaked at 9.7 GB on a 24,000-cell
        /// landscape: every block went to the large-object heap). Cells that do not exist cost one lookup and are not kept.
        /// </summary>
        private sealed class BlockCache
        {
            /// <summary>
            /// More than one parent's grid (64 cells): while a grid is gathered, the least recently used cell is never one
            /// that grid already holds, so a reused block is never one still in use.
            /// </summary>
            private const int Capacity = 72;
            private Func<ulong, bool> exists;
            private Func<ulong, BlockData, bool> fill;
            private readonly Dictionary<ulong, LinkedListNode<(ulong Id, BlockData Block)>> map = new();
            private readonly LinkedList<(ulong Id, BlockData Block)> order = new();
            private readonly Stack<BlockData> free = new();
            public int Loads;

            /// <summary>Forgets the cells (their blocks are kept for reuse) and reads from another level.</summary>
            public void Reset(Func<ulong, bool> exists, Func<ulong, BlockData, bool> fill)
            {
                this.exists = exists;
                this.fill = fill;
                foreach ((ulong _, BlockData block) in order)
                    free.Push(block);
                map.Clear();
                order.Clear();
            }

            public BlockData Get(ulong id)
            {
                if (map.TryGetValue(id, out var node))
                {
                    order.Remove(node);
                    order.AddFirst(node);
                    return node.Value.Block;
                }
                if (!exists(id))
                    return null;
                BlockData block;
                if (free.Count > 0)
                    block = free.Pop();
                else if (map.Count >= Capacity)
                {
                    var last = order.Last;
                    map.Remove(last.Value.Id);
                    order.RemoveLast();
                    block = last.Value.Block;
                }
                else
                    block = new BlockData();
                if (!fill(id, block))
                {
                    free.Push(block);
                    return null;
                }
                Loads++;
                map[id] = order.AddFirst((id, block));
                return block;
            }
        }

        /// <summary>
        /// The 4 × 4 × 4 child-level cells around a parent P: cells 2P − 1 .. 2P + 2 per axis, the children at grid
        /// 1 .. 2 (<see cref="GridIndex"/>). Null where a cell does not exist (also below coordinate 0, where the client's
        /// neighbour step FUN_142a75720 gives the invalid id DAT_145eb4710).
        /// </summary>
        private static BlockData[] Grid(ulong parentId, BlockCache source) => Grid(parentId, source.Get);

        /// <summary><see cref="Grid(ulong, BlockCache)"/> from any lookup (null = no such cell).</summary>
        internal static BlockData[] Grid(ulong parentId, Func<ulong, BlockData> cells)
        {
            (uint level, uint px, uint py, uint pz) = TerrainStore.Decode(parentId);
            var grid = new BlockData[64];
            for (int gz = 0; gz < 4; gz++)
                for (int gx = 0; gx < 4; gx++)
                    for (int gy = 0; gy < 4; gy++)
                    {
                        long cx = 2L * px - 1 + gx, cy = 2L * py - 1 + gy, cz = 2L * pz - 1 + gz;
                        if (cx >= 0 && cy >= 0 && cz >= 0)
                            grid[GridIndex(gx, gy, gz)] = cells(TerrainStore.CellId(level - 1, (uint)cx, (uint)cy, (uint)cz));
                    }
            return grid;
        }

        /// <summary>The grid's layout: cell (gx, gy, gz), each 0 .. 3, at (gz · 4 + gx) · 4 + gy (y fastest, like voxels).</summary>
        internal static int GridIndex(int gx, int gy, int gz) => (gz * 4 + gx) * 4 + gy;

        /// <summary>
        /// Single-child form, for tests: <paramref name="parent"/> gets what updateBlockLOD writes from a store that holds
        /// only <paramref name="child"/> (no neighbours).
        /// </summary>
        internal static void Downsample(ulong childId, BlockData child, BlockData parent)
        {
            (_, uint cx, uint cy, uint cz) = TerrainStore.Decode(childId);
            var grid = new BlockData[64];
            grid[GridIndex(1 + (int)(cx & 1), 1 + (int)(cy & 1), 1 + (int)(cz & 1))] = child;
            UpdateBlockLod(Parent(childId), grid, parent, new Scratch());
        }
    }
}
