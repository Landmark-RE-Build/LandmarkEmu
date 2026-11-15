// TerrainEdits.Diffs.cs: part of the partial class TerrainEdits (main file: TerrainEdits.cs).
//
// Player edits as the client sends them (an 8000-byte changed mask plus a cell): the material difference, the edit
// permission check, applying a diff, the two-step prepare / commit of a build edit with the NewVersion 0 rule, and the
// changed-mask indices. The diagnostic Compare stays in the main file with LastOutside (its doc comment sits on that
// initialised field), as does lastZeroEdit.

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainEdits
    {
        /// <summary>Test: replaces a cell's overlay with saved block data (dev "poitest").</summary>
        public static void SetOverlay(ulong id, byte[] saved, uint zone = 0)
        {
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(id, PoiLayer), out Overlay overlay))
                    Of(zone)[Key(id, PoiLayer)] = overlay = new Overlay();
                overlay.Blocks.Load(saved);
                overlay.Version++;
                MarkDirty(zone, Key(id, PoiLayer), overlay);
            }
        }

        /// <summary>
        /// Net solid voxels per material an edit would add (positive) or take away (negative), against the server's
        /// overlay. Voxels the overlay doesn't hold (the generated ground) count as nothing.
        /// </summary>
        public static Dictionary<ushort, int> MaterialDelta(ulong id, byte[] changed, BlockData result, uint zone = 0,
            uint layer = BuildLayer)
        {
            var delta = new Dictionary<ushort, int>();
            void Add(ushort material, int n)
            {
                if (material != 0)
                    delta[material] = delta.GetValueOrDefault(material) + n;
            }
            // Ore veins lie under the edits (as in BuildUpdate): the client's result carries the vein ore it was sent,
            // so a vein voxel the overlay doesn't set was already there. Without this, editing near a vein charged
            // for its ore (Raw Marble → "needs Cut Marble", 2026-10-13). Removing vein ore with build tools refunds
            // nothing: it was never paid for (ore is gathered with a pick, outside build sites).
            // Most cells have no vein: skip the 384 KB scratch cell for them (big brushes touch 100+ cells).
            BlockData veins = OreVeins.Known(id, zone) ? new BlockData() : null;
            bool hasVeins = veins != null && OreVeins.Compose(id, zone, veins);
            lock (sync)
            {
                Of(zone).TryGetValue(Key(id, layer), out Overlay overlay);
                for (int i = 0; i < BlockData.Count; i++)
                {
                    if ((changed[i >> 3] & (1 << (7 - (i & 7)))) == 0)
                        continue;
                    if ((result.Flags[i] & 1) != 0)
                        Add(result.Materials[i], 1);
                    if (overlay != null && overlay.Blocks.Flags[i] != 0)
                    {
                        if ((overlay.Blocks.Flags[i] & 1) != 0)
                            Add(overlay.Blocks.Materials[i], -1);
                    }
                    else if (hasVeins && veins.Flags[i] != 0 && (result.Flags[i] & 1) != 0
                        && result.Materials[i] == veins.Materials[i])
                        Add(veins.Materials[i], -1);   // ore left as it was: no charge (and no refund when it goes)
                }
            }
            return delta;
        }

        /// <summary>
        /// Would every voxel an edit changes be allowed by <paramref name="mayEdit"/> (global units)? The zone's
        /// permission check (ZoneTerrain.MayApply) runs it with the player's claim permissions.
        /// </summary>
        public static bool MayApply(ulong id, byte[] changed, Func<double, double, double, bool> mayEdit)
        {
            (uint level, uint cx, uint cy, uint cz) = TerrainStore.Decode(id);
            if (level != Level)
                return false;
            double ox = cx * CellSize, oy = cy * CellSize, oz = cz * CellSize;
            for (int i = 0; i < BlockData.Count; i++)
            {
                if ((changed[i >> 3] & (1 << (7 - (i & 7)))) == 0)
                    continue;
                int y = i % BlockData.Size, x = i / BlockData.Size % BlockData.Size, z = i / (BlockData.Size * BlockData.Size);
                if (!mayEdit(ox + (x + 0.5) * VoxelSize, oy + (y + 0.5) * VoxelSize, oz + (z + 0.5) * VoxelSize))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// A player's build edit (ApplyDiffRequest): every voxel set in <paramref name="changed"/> (8000-byte mask, MSB
        /// first) takes its value from <paramref name="result"/>. Refused (false) when any changed voxel lies where
        /// <paramref name="mayEdit"/> says no (global units).
        /// </summary>
        public static bool ApplyDiff(ulong id, byte[] changed, BlockData result, Func<double, double, double, bool> mayEdit, out int voxels, uint zone = 0,
            ulong owner = 0, uint layer = BuildLayer)
        {
            voxels = 0;
            (uint level, uint cx, uint cy, uint cz) = TerrainStore.Decode(id);
            if (level != Level)
                return false;
            double ox = cx * CellSize, oy = cy * CellSize, oz = cz * CellSize;
            List<int> indices = ChangedIndices(changed);
            // Index order: y fastest, then x, then z (VoxelIndex). Null mayEdit: already checked (Building).
            if (mayEdit != null)
                foreach (int i in indices)
                {
                    int y = i % BlockData.Size, x = i / BlockData.Size % BlockData.Size, z = i / (BlockData.Size * BlockData.Size);
                    if (!mayEdit(ox + (x + 0.5) * VoxelSize, oy + (y + 0.5) * VoxelSize, oz + (z + 0.5) * VoxelSize))
                        return false;
                }
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                    Of(zone)[Key(id, layer)] = overlay = new Overlay();
                foreach (int i in indices)
                {
                    overlay.Blocks.Flags[i] = result.Flags[i];
                    overlay.Blocks.Materials[i] = result.Materials[i];
                    overlay.Blocks.Offsets[i * 3] = result.Offsets[i * 3];
                    overlay.Blocks.Offsets[i * 3 + 1] = result.Offsets[i * 3 + 1];
                    overlay.Blocks.Offsets[i * 3 + 2] = result.Offsets[i * 3 + 2];
                }
                overlay.Version++;
                MarkDirty(zone, Key(id, layer), overlay);
            }
            // The builder owns what the edit left solid; what it emptied or healed is nobody's (Voxel Vision).
            VoxelOwnership.Set(zone, id, indices, i => (result.Flags[i] & 1) != 0 && result.Materials[i] != 0, owner);
            voxels = indices.Count;
            return true;
        }

        /// <summary>
        /// First half of a build edit, one read-only pass per cell: the voxels the edit changes, their current values
        /// in the layer (the undo record's "before") and the material difference it would make (solid voxels of the
        /// result minus solid voxels it replaces). Nothing is written, so a refused edit costs nothing more.
        /// </summary>
        public static (int[] Indices, List<VoxelValue> Before) Prepare(ulong id, byte[] changed, BlockData result, uint zone,
            Dictionary<ushort, int> delta, uint layer = BuildLayer)
        {
            int[] indices = ChangedIndices(changed).ToArray();
            var before = new List<VoxelValue>(indices.Length);
            lock (sync)
            {
                Of(zone).TryGetValue(Key(id, layer), out Overlay overlay);
                BlockData blocks = overlay?.Blocks;
                foreach (int i in indices)
                {
                    if ((result.Flags[i] & 1) != 0 && result.Materials[i] != 0)
                        delta[result.Materials[i]] = delta.GetValueOrDefault(result.Materials[i]) + 1;
                    if (blocks == null)
                    {
                        before.Add(new VoxelValue(i, 0, 0, 0, 0, 0));
                        continue;
                    }
                    byte flags = blocks.Flags[i];
                    ushort material = blocks.Materials[i];
                    if ((flags & 1) != 0 && material != 0)
                        delta[material] = delta.GetValueOrDefault(material) - 1;
                    before.Add(new VoxelValue(i, flags, material, blocks.Offsets[i * 3], blocks.Offsets[i * 3 + 1], blocks.Offsets[i * 3 + 2]));
                }
            }
            return (indices, before);
        }

        /// <summary>
        /// May an edit with BaseVersion 0 from <paramref name="owner"/> go into this cell's building layer? Yes when their own
        /// NewVersion-0 edit made its current version (the client then still holds BaseVersion 0) and nobody changed the
        /// layer since; anyone else's change gave it another version, so the edit is stale as before.
        /// </summary>
        public static bool AcceptsBaseZero(ulong cell, uint zone, ulong owner)
        {
            lock (sync)
                return Of(zone).TryGetValue(Key(cell, BuildLayer), out Overlay overlay)
                    && lastZeroEdit.TryGetValue((Of(zone), Key(cell, BuildLayer)), out var last)
                    && last.Owner == owner && last.Version == overlay.Version;
        }

        /// <summary>
        /// Does an edit's base version name the content the server holds in the cell's building layer, although it isn't
        /// the server's version number? A layer the server writes itself (heal, undo / redo, Delete / Cut, paste:
        /// <see cref="Write"/>) gets a counter; the client re-stamps the same content with its own version on its next
        /// local commit — CRC32 of its compressed layer, 0 for an empty one (<see cref="ClientLayerCodec"/>) [P] — so the
        /// builder's next edit there came with a base the server did not know and was refused as stale: in all 42 logged
        /// refusals the server's content was exactly the client's (player report 2026-10-31: a sphere Remove left a
        /// straight-edged section standing; trace/0695/stale-terrain.md). Base 0: the layer is empty. Any other base: the
        /// client's version of the server's content equals it (classic zlib needed; without it only empty layers pass). A
        /// real conflict — someone else changed the cell — still differs.
        /// </summary>
        public static bool HoldsClientCopy(ulong cell, uint zone, uint baseVersion)
        {
            if (TerrainStore.Decode(cell).Level > Level)
                return false;
            // The placed-design lookup follows the layer's block data in what the client holds (BuildUpdate); built before
            // the store lock, as there: it reads the ownership grids, which have their own.
            byte[] instances = baseVersion == 0 ? null
                : TemplateInstanceLookup.BlobFor(zone, cell, (c, placer) => VoxelOwnership.OwnedIn(zone, c, placer));
            byte[] raw;
            lock (sync)
            {
                BlockData blocks = Of(zone).TryGetValue(Key(cell, BuildLayer), out Overlay overlay) ? overlay.Blocks : null;
                bool empty = blocks == null || Array.TrueForAll(blocks.Flags, f => f == 0);
                if (baseVersion == 0 || empty)
                    return baseVersion == 0 && empty;
                raw = instances != null ? blocks.Serialize().Concat(instances).ToArray() : blocks.Serialize();
            }
            return ClientLayerCodec.Version(raw) == baseVersion;
        }

        /// <summary>
        /// Second half of a build edit: writes the result's values at the prepared voxels into the layer (one pass) and
        /// returns them as the undo record's "after". Solid voxels become <paramref name="owner"/>'s, the rest nobody's.
        /// </summary>
        public static List<VoxelValue> Commit(ulong id, int[] indices, BlockData result, uint zone, ulong owner, uint layer = BuildLayer,
            uint clientVersion = 0)
        {
            var after = new List<VoxelValue>(indices.Length);
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                    Of(zone)[Key(id, layer)] = overlay = new Overlay();
                BlockData blocks = overlay.Blocks;
                foreach (int i in indices)
                {
                    byte flags = result.Flags[i], o0 = result.Offsets[i * 3], o1 = result.Offsets[i * 3 + 1], o2 = result.Offsets[i * 3 + 2];
                    ushort material = result.Materials[i];
                    blocks.Flags[i] = flags;
                    blocks.Materials[i] = material;
                    blocks.Offsets[i * 3] = o0;
                    blocks.Offsets[i * 3 + 1] = o1;
                    blocks.Offsets[i * 3 + 2] = o2;
                    after.Add(new VoxelValue(i, flags, material, o0, o1, o2));
                }
                // The client sends the version it gave the layer after this edit (CRC32 of its compressed layer,
                // CompressBlockData); adopting it keeps the server's and the client's versions equal, so its cached copy
                // stays valid (no re-download) and the next edit's base version can be checked.
                // NewVersion 0 (seen on 0.695 Add-tool clicks, 2026-10-24): the builder keeps sending BaseVersion 0 on the
                // next clicks, so a new version made them "not applied" (stale) — the org's #12 kept the old version for
                // that. But the content changed, and everything keyed by version (manifest notes, the zone-in manifest,
                // the remote service's body cache, LOD copies; a new cell left at 0 was not listed at all) then treated
                // the cell as unchanged: other players and later logins never saw the edit (trace/0695/phaseE4-logic.md
                // F1). So the layer gets a new non-zero version, and the editor's next BaseVersion 0 is accepted for as
                // long as nobody else changed the cell (<see cref="AcceptsBaseZero"/>).
                if (clientVersion != 0)
                {
                    overlay.Version = clientVersion;
                    lastZeroEdit.Remove((Of(zone), Key(id, layer)));
                }
                else
                {
                    overlay.Version = overlay.Version + 1 == 0 ? 1 : overlay.Version + 1;
                    lastZeroEdit[(Of(zone), Key(id, layer))] = (owner, overlay.Version);
                }
                MarkDirty(zone, Key(id, layer), overlay);
            }
            VoxelOwnership.Set(zone, id, indices, i => (result.Flags[i] & 1) != 0 && result.Materials[i] != 0, owner);
            return after;
        }

        public static List<int> ChangedIndices(byte[] changed)
        {
            var indices = new List<int>(4096);
            for (int b = 0; b < changed.Length; b++)
            {
                byte bits = changed[b];
                if (bits == 0)
                    continue;
                for (int k = 0; k < 8; k++)
                    if ((bits & (0x80 >> k)) != 0)
                        indices.Add(b * 8 + k);
            }
            return indices;
        }

        /// <summary>Net solid voxels per material that writing <paramref name="values"/> would add (+) or remove (−).</summary>
        public static Dictionary<ushort, int> MaterialDelta(ulong id, List<VoxelValue> values, uint zone = 0, uint layer = BuildLayer)
        {
            var delta = new Dictionary<ushort, int>();
            lock (sync)
            {
                Of(zone).TryGetValue(Key(id, layer), out Overlay overlay);
                foreach (VoxelValue v in values)
                {
                    if ((v.Flags & 1) != 0 && v.Material != 0)
                        delta[v.Material] = delta.GetValueOrDefault(v.Material) + 1;
                    if (overlay != null && (overlay.Blocks.Flags[v.Index] & 1) != 0 && overlay.Blocks.Materials[v.Index] != 0)
                        delta[overlay.Blocks.Materials[v.Index]] = delta.GetValueOrDefault(overlay.Blocks.Materials[v.Index]) - 1;
                }
            }
            return delta;
        }
    }
}
