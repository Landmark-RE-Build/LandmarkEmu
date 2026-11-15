// TerrainEdits.Cells.cs: part of the partial class TerrainEdits (main file: TerrainEdits.cs).
//
// Reading and writing single voxels and whole cell layers (the sparse undo / redo values), the dev cell report, the
// local / global coordinate helpers and the solidity read used for whole-site checks.

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainEdits
    {
        /// <summary>A global voxel's level-2 cell and its index there.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static (ulong Cell, int Index) Locate(long vx, long vy, long vz)
        {
            long cellX = Math.DivRem(vx, BlockData.Size, out long ix), cellY = Math.DivRem(vy, BlockData.Size, out long iy),
                cellZ = Math.DivRem(vz, BlockData.Size, out long iz);
            if (ix < 0) { ix += BlockData.Size; cellX--; }
            if (iy < 0) { iy += BlockData.Size; cellY--; }
            if (iz < 0) { iz += BlockData.Size; cellZ--; }
            return (TerrainStore.CellId(Level, (uint)cellX, (uint)cellY, (uint)cellZ), VoxelIndex((int)ix, (int)iy, (int)iz));
        }

        /// <summary>One overlay voxel's stored value (sparse undo/redo records).</summary>
        public readonly record struct VoxelValue(int Index, byte Flags, ushort Material, byte O0, byte O1, byte O2);

        /// <summary>
        /// The overlay's current values of the voxels set in <paramref name="changed"/> (all zero where the cell has no
        /// overlay: zero = no override, the generated ground shows).
        /// </summary>
        public static List<VoxelValue> Read(ulong id, byte[] changed, uint zone = 0, uint layer = BuildLayer)
        {
            List<int> indices = ChangedIndices(changed);
            var values = new List<VoxelValue>(indices.Count);
            lock (sync)
            {
                Of(zone).TryGetValue(Key(id, layer), out Overlay overlay);
                foreach (int i in indices)
                {
                    values.Add(overlay == null ? new VoxelValue(i, 0, 0, 0, 0, 0)
                        : new VoxelValue(i, overlay.Blocks.Flags[i], overlay.Blocks.Materials[i],
                            overlay.Blocks.Offsets[i * 3], overlay.Blocks.Offsets[i * 3 + 1], overlay.Blocks.Offsets[i * 3 + 2]));
                }
            }
            return values;
        }

        /// <summary>
        /// Clears every override in a cell (dev "clearcell": the generated ground shows again); the zone sends it out.
        /// </summary>
        public static void ClearCell(ulong id, uint zone)
        {
            lock (sync)
                for (uint layer = 0; layer < LayerCount; layer++)
                {
                    if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                        continue;
                    Array.Clear(overlay.Blocks.Flags);
                    Array.Clear(overlay.Blocks.Materials);
                    Array.Clear(overlay.Blocks.Offsets);
                    overlay.Version++;
                    MarkDirty(zone, Key(id, layer), overlay);
                }
            VoxelOwnership.ClearCell(zone, id);
        }

        /// <summary>
        /// Writes stored voxel values back into a cell's overlay (undo / redo, paste). Solid voxels written become
        /// <paramref name="owner"/>'s and the others nobody's (Voxel Vision); owner 0 leaves ownership alone. Interior
        /// empty space (0xFFFC) is never stored as a material: a value carrying it is written as air (the paste paths
        /// already resolve it, Building.PastedMaterial; this keeps any other writer from storing it: <see cref="RepairInteriorAir"/>).
        /// </summary>
        public static void Write(ulong id, List<VoxelValue> values, uint zone = 0, ulong owner = 0, uint layer = BuildLayer)
        {
            if (values.Exists(v => (v.Flags & 1) != 0 && v.Material == VoxelTemplate.InteriorAir))
                values = values.Select(v => (v.Flags & 1) != 0 && v.Material == VoxelTemplate.InteriorAir ? v with { Material = 0 } : v).ToList();
            if (owner != 0)
            {
                var solid = values.Where(v => (v.Flags & 1) != 0 && v.Material != 0).Select(v => v.Index).ToHashSet();
                VoxelOwnership.Set(zone, id, values.Select(v => v.Index), solid.Contains, owner);
            }
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                    Of(zone)[Key(id, layer)] = overlay = new Overlay();
                foreach (VoxelValue v in values)
                {
                    overlay.Blocks.Flags[v.Index] = v.Flags;
                    overlay.Blocks.Materials[v.Index] = v.Material;
                    overlay.Blocks.Offsets[v.Index * 3] = v.O0;
                    overlay.Blocks.Offsets[v.Index * 3 + 1] = v.O1;
                    overlay.Blocks.Offsets[v.Index * 3 + 2] = v.O2;
                }
                overlay.Version++;
                MarkDirty(zone, Key(id, layer), overlay);
            }
        }

        /// <summary>
        /// Developer report (dev "cellstats"): what each stored layer of the cell at a local point holds — solid voxels
        /// per material, carving (air) voxels, vertex-only voxels.
        /// </summary>
        public static string Describe(Vector3 local, uint zone)
        {
            ulong cell = CellAt(local);
            var text = new System.Text.StringBuilder($"cell {cell:X16}:");
            lock (sync)
                for (uint layer = 0; layer < LayerCount; layer++)
                {
                    if (!Of(zone).TryGetValue(Key(cell, layer), out Overlay overlay))
                        continue;
                    BlockData b = overlay.Blocks;
                    var solids = new Dictionary<ushort, int>();
                    int air = 0, vertexOnly = 0;
                    for (int i = 0; i < BlockData.Count; i++)
                    {
                        if (b.Flags[i] == 0) continue;
                        if ((b.Flags[i] & 1) == 0) { vertexOnly++; continue; }
                        if (b.Materials[i] == 0) air++;
                        else solids[b.Materials[i]] = solids.GetValueOrDefault(b.Materials[i]) + 1;
                    }
                    text.Append($" layer {layer}: air {air}, vertex-only {vertexOnly}, solid "
                        + string.Join(", ", solids.OrderByDescending(x => x.Value).Take(6).Select(x => $"{x.Key}×{x.Value}")) + ";");
                }
            return text.ToString();
        }

        /// <summary>The level-2 cell containing a local point.</summary>
        public static ulong CellAt(Vector3 local)
        {
            (double x, double y, double z) = ToGlobal(local);
            return TerrainStore.CellId(Level, (uint)Math.Floor(x / CellSize), (uint)Math.Floor(y / CellSize),
                (uint)Math.Floor(z / CellSize));
        }

        /// <summary>
        /// Client local metres → global decimetres (local × 10 + zone origin).
        /// </summary>
        public static (double X, double Y, double Z) ToGlobal(Vector3 local)
            => (local.X * 10 + TerrainStore.ZoneOrigin.X, local.Y * 10 + TerrainStore.ZoneOrigin.Y,
                local.Z * 10 + TerrainStore.ZoneOrigin.Z);

        /// <summary>Global decimetres → client local metres ((global − zone origin) / 10, in double, then to float).</summary>
        public static Vector3 ToLocal(double x, double y, double z)
            => new((float)((x - TerrainStore.ZoneOrigin.X) / 10), (float)((y - TerrainStore.ZoneOrigin.Y) / 10),
                (float)((z - TerrainStore.ZoneOrigin.Z) / 10));

        /// <summary>
        /// Does the server hold anything for this cell (an edited layer, ore veins, or a coarse copy)?
        /// </summary>
        public static bool Has(ulong cellId, uint zone = 0)
        {
            lock (sync)
                for (uint layer = 0; layer < LayerCount; layer++)
                    if (Of(zone).ContainsKey(Key(cellId, layer)))
                        return true;
            return OreVeins.Known(cellId, zone) || TerrainLod.Has(cellId, zone == 0 ? Home : zone);
        }

        /// <summary>Does the store hold a voxel layer of this cell (not ore veins or coarse copies)? (SolidityGrid.)</summary>
        public static bool HasLayers(ulong cellId, uint zone)
        {
            lock (sync)
                for (uint layer = 0; layer < LayerCount; layer++)
                    if (Of(zone).ContainsKey(Key(cellId, layer)))
                        return true;
            return false;
        }

        /// <summary>
        /// The composite solidity of a cell's stored layers for the creature navigation (<see cref="SolidityGrid"/>, OPEN-LEADS
        /// L133): <paramref name="state"/> (64,000, BlockData order) gets 0 = no layer writes the voxel (the generated ground
        /// shows), 1 = air (material 0 / InteriorAir), 2 = solid, layers 0, 1, 2 in that order with a later layer's written
        /// voxel over an earlier one's (what the client draws). False when no layer is stored. Reads without expanding: an
        /// expanded layer is read in place under the store's lock; a compact or spilled one has its saved bytes taken under
        /// the lock and only its flags and materials decompressed after it (into <paramref name="flags"/> /
        /// <paramref name="materials"/>), so a whole site read neither holds the lock long nor keeps 384 KB per cell.
        /// </summary>
        public static bool Solidity(ulong cellId, uint zone, byte[] state, byte[] flags, ushort[] materials)
        {
            Array.Clear(state);
            bool any = false;
            for (uint layer = 0; layer < LayerCount; layer++)
            {
                byte[] saved = null;
                lock (sync)
                {
                    if (!Of(zone).TryGetValue(Key(cellId, layer), out Overlay overlay))
                        continue;
                    any = true;
                    if (overlay.Expanded)
                    {
                        Compose(overlay.Blocks.Flags, overlay.Blocks.Materials, state);
                        continue;
                    }
                    saved = overlay.SavedBytes();
                }
                if (saved == null || !BlockData.LoadSolidity(saved, flags, materials))
                    continue;
                Compose(flags, materials, state);
            }
            return any;
        }

        private static void Compose(byte[] flags, ushort[] materials, byte[] state)
        {
            for (int i = 0; i < BlockData.Count; i++)
                if ((flags[i] & 1) != 0)
                    state[i] = materials[i] is 0 or VoxelTemplate.InteriorAir ? (byte)1 : (byte)2;
        }
    }
}
