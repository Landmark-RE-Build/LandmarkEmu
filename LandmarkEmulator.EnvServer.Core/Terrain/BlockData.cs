using System;
using System.Collections.Generic;
using System.IO;

namespace LandmarkEmulator.WorldServer.Game.Terrain
{
    /// <summary>
    /// A cell's voxels (VoxelFarm CBlockData): 40 × 40 × 40 voxels, each with flags (bit 0 = has a material,
    /// bit 1 = has a surface offset), a u16 material and a 3-byte offset inside the voxel (0.5 = centre).
    /// Clients build the cell mesh from these themselves, which is how edits reach every player
    /// (CellsUpdate entry with version 0 → CellBlocks, client FUN_143f52470).
    /// </summary>
    public class BlockData
    {
        public const int Size = 40;
        public const int Count = Size * Size * Size;
        /// <summary>The offset byte for 0.5 (client DAT_14552de88 (0.589; 0.695 DAT_14560e128)).</summary>
        public const byte CentreOffset = 128;

        public byte[] Flags { get; } = new byte[Count];
        public ushort[] Materials { get; } = new ushort[Count];
        public byte[] Offsets { get; } = new byte[Count * 3];

        // y fastest: the order of every cell blob, template cell and overlay (docs/terrain.md "Voxel index";
        // TerrainEdits.VoxelIndex). It was x fastest until 2026-10-16, which swapped x and y inside cells for its three
        // callers (Outposts.StandingSpot, two dev commands) and, through VoxelTemplate.StampAt, the ruins' stamps.
        public static int Index(int x, int y, int z) => y + Size * (x + Size * z);

        /// <summary>
        /// Makes a voxel solid with a material and a centred vertex (flags: material + offset).
        /// </summary>
        public void SetSolid(int index, ushort material)
        {
            Flags[index] = 3;
            Materials[index] = material;
            Offsets[index * 3] = Offsets[index * 3 + 1] = Offsets[index * 3 + 2] = CentreOffset;
        }

        /// <summary>
        /// SerializeBlockData (client FUN_143f86db0), format 2: u32 2, 8000-byte occupancy bitmask (MSB first), u32 n +
        /// flags of occupied voxels, bool palette, then either u32 n + u16 materials or (u32 n + u16 palette,
        /// u32 n + u8 indices), then u32 n + 3-byte offsets. Flag extras: 0x40 material 0, 0x80 palette index 1
        /// (not stored), 0x20 centre offset (not stored).
        /// </summary>
        public byte[] Serialize()
        {
            // The same bytes as the first version of this method (List<> and a Dictionary per voxel, a BinaryWriter): every
            // answer to a cell request goes through here, and on real generated cells (about 60,000 of the 64,000 voxels
            // occupied) it was 0.83 ms of the 0.92 ms a cell cost on the world tick (2026-12-18). Scratch buffers are kept per
            // thread, so a call allocates only its result.
            SerializeScratch w = scratch ??= new SerializeScratch();
            int[] paletteOf = w.PaletteOf;   // material → 1-based palette index (0 = not in the palette yet)
            byte[] mask = w.Mask, flags = w.Flags, indices = w.Indices, offsets = w.Offsets;
            ushort[] allMaterials = w.AllMaterials, palette = w.Palette;
            Array.Clear(mask);
            int flagCount = 0, paletteCount = 0, indexCount = 0, materialCount = 0, offsetCount = 0;
            for (int i = 0; i < Count; i++)
            {
                byte flag = Flags[i];
                if (flag == 0)
                    continue;
                mask[i >> 3] |= (byte)(1 << (7 - (i & 7)));
                if ((flag & 1) != 0)
                {
                    ushort material = Materials[i];
                    if (material == 0)
                        flag |= 0x40;
                    else
                    {
                        allMaterials[materialCount++] = material;
                        int index = paletteOf[material];
                        if (index == 0)
                        {
                            palette[paletteCount++] = material;
                            paletteOf[material] = index = paletteCount;
                        }
                        if (index == 1)
                            flag |= 0x80;
                        else
                            indices[indexCount++] = (byte)index;
                    }
                }
                if ((flag & 2) != 0)
                {
                    byte a = Offsets[i * 3], b = Offsets[i * 3 + 1], c = Offsets[i * 3 + 2];
                    if (a == CentreOffset && b == CentreOffset && c == CentreOffset)
                        flag |= 0x20;
                    else
                    {
                        offsets[offsetCount++] = a;
                        offsets[offsetCount++] = b;
                        offsets[offsetCount++] = c;
                    }
                }
                flags[flagCount++] = flag;
            }
            for (int i = 0; i < paletteCount; i++)
                paletteOf[palette[i]] = 0;   // the lookup is shared by the next call

            bool usePalette = paletteCount < 0x100;
            int size = 4 + mask.Length + 4 + flagCount + 1
                + (usePalette ? 4 + 2 * paletteCount + 4 + indexCount : 4 + 2 * materialCount)
                + 4 + offsetCount;
            var result = new byte[size];
            Span<byte> o = result;
            int at = 0;
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(o[at..], 2u); at += 4;
            mask.CopyTo(o[at..]); at += mask.Length;
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(o[at..], flagCount); at += 4;
            flags.AsSpan(0, flagCount).CopyTo(o[at..]); at += flagCount;
            o[at++] = usePalette ? (byte)1 : (byte)0;
            if (usePalette)
            {
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(o[at..], paletteCount); at += 4;
                for (int i = 0; i < paletteCount; i++, at += 2)
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(o[at..], palette[i]);
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(o[at..], indexCount); at += 4;
                indices.AsSpan(0, indexCount).CopyTo(o[at..]); at += indexCount;
            }
            else
            {
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(o[at..], materialCount); at += 4;
                for (int i = 0; i < materialCount; i++, at += 2)
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(o[at..], allMaterials[i]);
            }
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(o[at..], offsetCount); at += 4;
            offsets.AsSpan(0, offsetCount).CopyTo(o[at..]);
            return result;
        }

        /// <summary>One thread's buffers for <see cref="Serialize"/> (the world tick and the Environment Server's worker each have one).</summary>
        private sealed class SerializeScratch
        {
            public readonly int[] PaletteOf = new int[65536];
            public readonly byte[] Mask = new byte[Count / 8], Flags = new byte[Count], Indices = new byte[Count], Offsets = new byte[Count * 3];
            public readonly ushort[] AllMaterials = new ushort[Count], Palette = new ushort[65536];
        }

        [ThreadStatic] private static SerializeScratch scratch;

        /// <summary>
        /// Reads SerializeBlockData format 2 (the inverse of <see cref="Serialize"/>) starting at <paramref name="offset"/>.
        /// Voxels not in the occupancy mask are left unset (flag 0).
        /// </summary>
        /// <summary>Keep vertex-only voxels from client diffs (see <see cref="Deserialize"/>).</summary>
        public static bool KeepVertexOnly;
        /// <summary>Vertex-only voxels seen in decoded block data (for the build log).</summary>
        public static long VertexOnlySeen;

        /// <summary>
        /// A u16 array's count, checked against the bytes left. The blob is the client's (Building / BuildingClipboard
        /// read ApplyDiff and paste bodies with it): the array used to be allocated at whatever count it named first, so one
        /// malformed edit packet with a count near 2^31 allocated (and zeroed) ~4 GB before reading failed, enough to get
        /// a world container killed for its memory (2026-10-18).
        /// </summary>
        private static int U16Count(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            long left = reader.BaseStream.Length - reader.BaseStream.Position;
            if (count < 0 || count > left / 2)
                throw new InvalidDataException($"Block data names {count} materials but has only {left} bytes left.");
            return count;
        }

        public static BlockData Deserialize(byte[] data, int offset = 0)
        {
            var blocks = new BlockData();
            using var reader = new BinaryReader(new MemoryStream(data, offset, data.Length - offset));
            if (reader.ReadUInt32() != 2)
                throw new InvalidDataException("Block data is not format 2.");
            byte[] mask = reader.ReadBytes(Count / 8);
            byte[] flags = reader.ReadBytes(reader.ReadInt32());
            bool usePalette = reader.ReadBoolean();
            ushort[] palette = null, materials;
            byte[] indices = null;
            if (usePalette)
            {
                palette = new ushort[U16Count(reader)];
                for (int i = 0; i < palette.Length; i++)
                    palette[i] = reader.ReadUInt16();
                indices = reader.ReadBytes(reader.ReadInt32());
                materials = null;
            }
            else
            {
                materials = new ushort[U16Count(reader)];
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = reader.ReadUInt16();
            }
            byte[] offsets = reader.ReadBytes(reader.ReadInt32());
            int f = 0, m = 0, o = 0;
            for (int i = 0; i < Count; i++)
            {
                if ((mask[i >> 3] & (1 << (7 - (i & 7)))) == 0)
                    continue;
                byte flag = flags[f++];
                // Vertex-only voxels (flag 2, no material bit): the client's own edits carry them on the generated side
                // of a surface, which is what keeps a sphere round and a line's slope smooth; without them the server's
                // copy of the cell comes back blocky / saw-toothed. The client meshes its own (its cache holds them), so
                // they are kept (WorldServer.json KeepVertexOnlyVoxels, default on; dev "vertexonly"). The server
                // writes its own only on the walls of dug holes (dig layer, TerrainEdits.SurfaceVertices).
                if ((flag & 1) == 0 && (flag & 2) != 0)
                {
                    System.Threading.Interlocked.Increment(ref VertexOnlySeen);
                    blocks.Flags[i] = KeepVertexOnly ? (byte)2 : (byte)0;
                }
                else
                    blocks.Flags[i] = (flag & 1) != 0 ? (byte)(flag & 3) : (byte)0;
                if ((flag & 1) != 0)
                {
                    if ((flag & 0x40) != 0)
                        blocks.Materials[i] = 0;
                    else if (usePalette)
                        blocks.Materials[i] = (flag & 0x80) != 0 ? palette[0] : palette[indices[m++] - 1];
                    else
                        blocks.Materials[i] = materials[m++];
                }
                if ((flag & 2) != 0 && (flag & 0x20) == 0)
                {
                    blocks.Offsets[i * 3] = offsets[o++];
                    blocks.Offsets[i * 3 + 1] = offsets[o++];
                    blocks.Offsets[i * 3 + 2] = offsets[o++];
                }
                else
                    blocks.Offsets[i * 3] = blocks.Offsets[i * 3 + 1] = blocks.Offsets[i * 3 + 2] = CentreOffset;
            }
            return blocks;
        }

        /// <summary>Compact storage form for the server's own files: zlib of flags, materials, offsets.</summary>
        public byte[] Save() => Save(System.IO.Compression.CompressionLevel.Optimal);

        /// <summary><see cref="Save"/> at a chosen compression level (Fastest for the in-memory compact copies).</summary>
        public byte[] Save(System.IO.Compression.CompressionLevel level)
        {
            using var output = new MemoryStream();
            using (var zlib = new System.IO.Compression.ZLibStream(output, level, true))
            {
                zlib.Write(Flags);
                zlib.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(Materials.AsSpan()));
                zlib.Write(Offsets);
            }
            return output.ToArray();
        }

        /// <summary>
        /// Restores a cell saved by <see cref="Save"/> (zlib of the flag, material and offset arrays).
        /// </summary>
        public void Load(byte[] saved)
        {
            using var input = new System.IO.Compression.ZLibStream(new MemoryStream(saved), System.IO.Compression.CompressionMode.Decompress);
            input.ReadExactly(Flags);
            input.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(Materials.AsSpan()));
            input.ReadExactly(Offsets);
        }

        /// <summary>
        /// Only the flags and materials of a cell saved by <see cref="Save"/> (the offsets after them are not decompressed):
        /// the creature navigation's solidity read (TerrainEdits.Solidity). False when the bytes are unreadable.
        /// </summary>
        public static bool LoadSolidity(byte[] saved, byte[] flags, ushort[] materials)
        {
            try
            {
                using var input = new System.IO.Compression.ZLibStream(new MemoryStream(saved), System.IO.Compression.CompressionMode.Decompress);
                input.ReadExactly(flags);
                input.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(materials.AsSpan()));
                return true;
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
            {
                return false;
            }
        }

        /// <summary>A CellsUpdate block layer blob: the client codec (A1B2C3D4, BE size, zlib) around Serialize().</summary>
        public byte[] ToLayerBlob() => TerrainStore.Pack(Serialize());

        /// <summary>A copy holding only the carved voxels (material 0); null when there are none.</summary>
        public BlockData AirOnly()
        {
            BlockData air = null;
            for (int i = 0; i < Count; i++)
            {
                if ((Flags[i] & 1) == 0 || Materials[i] != 0)
                    continue;
                air ??= new BlockData();
                air.Flags[i] = Flags[i];
                air.Offsets[i * 3] = Offsets[i * 3];
                air.Offsets[i * 3 + 1] = Offsets[i * 3 + 1];
                air.Offsets[i * 3 + 2] = Offsets[i * 3 + 2];
            }
            return air;
        }
    }
}
