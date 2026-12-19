using LandmarkEmulator.WorldServer.Game.Terrain;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// BlockData.Serialize builds every cell body the zone sends (SerializeBlockData format 2). It was rewritten on 2026-12-18
    /// to stop allocating per voxel (0.83 ms a real generated cell); the bytes must be exactly those of the first version,
    /// which is kept here as the reference.
    /// </summary>
    public class BlockDataSerializeTests
    {
        /// <summary>The first version of BlockData.Serialize, unchanged.</summary>
        private static byte[] Reference(BlockData b)
        {
            var mask = new byte[BlockData.Count / 8];
            var flags = new List<byte>();
            var palette = new List<ushort>();
            var paletteIndex = new Dictionary<ushort, int>();
            var indices = new List<byte>();
            var allMaterials = new List<ushort>();
            var offsets = new List<byte>();
            for (int i = 0; i < BlockData.Count; i++)
            {
                byte flag = b.Flags[i];
                if (flag == 0)
                    continue;
                mask[i >> 3] |= (byte)(1 << (7 - (i & 7)));
                if ((flag & 1) != 0)
                {
                    ushort material = b.Materials[i];
                    if (material == 0)
                        flag |= 0x40;
                    else
                    {
                        allMaterials.Add(material);
                        if (!paletteIndex.TryGetValue(material, out int index))
                        {
                            palette.Add(material);
                            paletteIndex[material] = index = palette.Count;
                        }
                        if (index == 1)
                            flag |= 0x80;
                        else
                            indices.Add((byte)index);
                    }
                }
                if ((flag & 2) != 0)
                {
                    byte a = b.Offsets[i * 3], bb = b.Offsets[i * 3 + 1], c = b.Offsets[i * 3 + 2];
                    if (a == BlockData.CentreOffset && bb == BlockData.CentreOffset && c == BlockData.CentreOffset)
                        flag |= 0x20;
                    else
                    {
                        offsets.Add(a);
                        offsets.Add(bb);
                        offsets.Add(c);
                    }
                }
                flags.Add(flag);
            }
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(2u);
            writer.Write(mask);
            writer.Write(flags.Count);
            writer.Write(flags.ToArray());
            bool usePalette = palette.Count < 0x100;
            writer.Write(usePalette);
            if (usePalette)
            {
                writer.Write(palette.Count);
                foreach (ushort material in palette)
                    writer.Write(material);
                writer.Write(indices.Count);
                writer.Write(indices.ToArray());
            }
            else
            {
                writer.Write(allMaterials.Count);
                foreach (ushort material in allMaterials)
                    writer.Write(material);
            }
            writer.Write(offsets.Count);
            writer.Write(offsets.ToArray());
            writer.Flush();
            return stream.ToArray();
        }

        /// <summary>A cell with the given share of voxels set, <paramref name="materials"/> distinct materials, a third of offsets off-centre.</summary>
        private static BlockData Cell(int seed, double fill, int materials)
        {
            var rng = new Random(seed);
            var b = new BlockData();
            for (int i = 0; i < BlockData.Count; i++)
            {
                if (rng.NextDouble() >= fill)
                    continue;
                byte flag = (byte)rng.Next(1, 4);   // material, offset, or both
                b.Flags[i] = flag;
                b.Materials[i] = (byte)rng.Next(0, 5) == 0 ? (ushort)0 : (ushort)rng.Next(1, materials + 1);
                bool off = rng.Next(3) == 0;
                b.Offsets[i * 3] = off ? (byte)rng.Next(256) : BlockData.CentreOffset;
                b.Offsets[i * 3 + 1] = off ? (byte)rng.Next(256) : BlockData.CentreOffset;
                b.Offsets[i * 3 + 2] = off ? (byte)rng.Next(256) : BlockData.CentreOffset;
            }
            return b;
        }

        [Fact]
        public void AnEmptyCell_SerializesAsBefore()
        {
            var b = new BlockData();
            Assert.Equal(Reference(b), b.Serialize());
        }

        [Fact]
        public void AFullSingleMaterialCell_SerializesAsBefore()
        {
            var b = new BlockData();
            for (int i = 0; i < BlockData.Count; i++)
                b.SetSolid(i, 7);
            Assert.Equal(Reference(b), b.Serialize());
        }

        [Theory]
        [InlineData(1, 0.02, 3)]
        [InlineData(2, 0.5, 40)]
        [InlineData(3, 0.93, 200)]     // like the generated cells: about 60,000 of 64,000 voxels
        [InlineData(4, 0.93, 255)]
        [InlineData(5, 0.93, 256)]     // 256 palette entries: the format switches to plain materials
        [InlineData(6, 0.9, 2000)]
        [InlineData(7, 1.0, 5000)]
        public void RandomCells_SerializeAsBefore(int seed, double fill, int materials)
        {
            BlockData b = Cell(seed, fill, materials);
            Assert.Equal(Reference(b), b.Serialize());
        }

        [Fact]
        public void CallsInAnyOrder_DoNotLeaveStateBehind()
        {
            // The palette lookup and buffers are shared by calls on a thread: a cell with thousands of materials, then one
            // with a few, then the first again, must each come out as the reference gives it.
            BlockData big = Cell(11, 0.9, 3000), small = Cell(12, 0.3, 4), empty = new();
            for (int round = 0; round < 3; round++)
                foreach (BlockData b in new[] { big, small, empty, small, big })
                    Assert.Equal(Reference(b), b.Serialize());
        }

        [Fact]
        public void TwoThreads_EachGetTheirOwnCorrectBytes()
        {
            BlockData a = Cell(21, 0.93, 150), b = Cell(22, 0.93, 400);
            byte[] expectedA = Reference(a), expectedB = Reference(b);
            Parallel.For(0, 400, i =>
            {
                if (i % 2 == 0)
                    Assert.Equal(expectedA, a.Serialize());
                else
                    Assert.Equal(expectedB, b.Serialize());
            });
        }

        [Fact]
        public void ASerializedCell_ReadsBackAsTheSameCell()
        {
            BlockData b = Cell(31, 0.8, 90);
            // Deserialize drops voxels that only carry an offset (client diffs; BlockData.KeepVertexOnly), so leave none.
            for (int i = 0; i < BlockData.Count; i++)
                if (b.Flags[i] == 2)
                    b.Flags[i] = 0;
            BlockData back = BlockData.Deserialize(b.Serialize());
            Assert.Equal(Reference(b), Reference(back));
        }
    }
}
