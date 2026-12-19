using System;
using LandmarkEmulator.WorldServer.Game.Terrain;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// The CellsUpdate the zone sends for an edited cell (TerrainEdits.BuildUpdate). A fast flight asks for hundreds of cells
    /// a request and the build runs on the world tick (2026-12-18: 37 s, then 46 s, at worst 9 s a tick step), so a cell held
    /// compact is answered without expanding it, and an empty layer reuses one blob. The bytes sent must not change.
    /// </summary>
    public class TerrainCellUpdateTests
    {
        private static List<TerrainEdits.VoxelValue> Voxels(int seed) => new()
        {
            new(TerrainEdits.VoxelIndex(2 + seed % 5, 2, 2), 3, 7, BlockData.CentreOffset, BlockData.CentreOffset, BlockData.CentreOffset),
            new(TerrainEdits.VoxelIndex(3, 4 + seed % 5, 5), 3, 9, 100, 140, BlockData.CentreOffset),
        };

        [Fact]
        public void ACompactCell_GivesTheSameBytesAsAnExpandedOne_AndStaysCompact()
        {
            uint zone = 9521;
            ulong cell = TerrainStore.CellId(TerrainEdits.Level, 160200, 130, 160200);
            try
            {
                TerrainEdits.Write(cell, Voxels(1), zone);
                Assert.Equal((true, false), TerrainEdits.Residency(cell, zone));
                byte[] expanded = TerrainEdits.BuildUpdate(cell, zone);

                TerrainEdits.Flush();
                TerrainEdits.CompactNow(all: true);
                Assert.Equal((false, true), TerrainEdits.Residency(cell, zone));
                byte[] compact = TerrainEdits.BuildUpdate(cell, zone);

                Assert.NotNull(expanded);
                Assert.Equal(expanded, compact);
                Assert.Equal((false, true), TerrainEdits.Residency(cell, zone));   // answering did not expand it
            }
            finally
            {
                TerrainEdits.ClearCell(cell, zone);
                TerrainEdits.Flush();
            }
        }

        [Fact]
        public void AnEmptyLayersBlob_IsTheSameBytesEveryTime_AsAnEmptyCellsLayerBlob()
        {
            uint zone = 9522;
            ulong cell = TerrainStore.CellId(TerrainEdits.Level, 160210, 130, 160210);
            try
            {
                TerrainEdits.Write(cell, Voxels(2), zone);
                byte[] first = TerrainEdits.BuildUpdate(cell, zone);
                byte[] second = TerrainEdits.BuildUpdate(cell, zone);
                Assert.Equal(first, second);
                // The update carries the empty cell's layer blob for each layer the server holds nothing in.
                byte[] empty = new BlockData().ToLayerBlob();
                Assert.True(Contains(first, empty));
            }
            finally
            {
                TerrainEdits.ClearCell(cell, zone);
                TerrainEdits.Flush();
            }
        }

        [Fact]
        public void ARequestForManyCompactCells_GivesEachItsOwnBytes_AndExpandsNone()
        {
            uint zone = 9523;
            var cells = Enumerable.Range(0, 40).Select(i => TerrainStore.CellId(TerrainEdits.Level, (uint)(160300 + i), 130, 160300)).ToList();
            try
            {
                for (int i = 0; i < cells.Count; i++)
                    TerrainEdits.Write(cells[i], Voxels(i), zone);
                byte[][] expected = cells.Select(c => TerrainEdits.BuildUpdate(c, zone)).ToArray();

                TerrainEdits.Flush();
                TerrainEdits.CompactNow(all: true);
                IReadOnlyList<byte[]> got = cells.Select(c => TerrainEdits.BuildUpdate(c, zone)).ToList();

                for (int i = 0; i < cells.Count; i++)
                {
                    Assert.Equal(expected[i], got[i]);
                    Assert.Equal((false, true), TerrainEdits.Residency(cells[i], zone));
                }
                // The scratch cell is reused: a different cell's bytes differ from the previous one's.
                Assert.NotEqual(got[0], got[1]);
            }
            finally
            {
                foreach (ulong cell in cells)
                    TerrainEdits.ClearCell(cell, zone);
                TerrainEdits.Flush();
            }
        }

        private static bool Contains(byte[] haystack, byte[] needle)
        {
            for (int i = 0; i + needle.Length <= haystack.Length; i++)
                if (haystack.AsSpan(i, needle.Length).SequenceEqual(needle))
                    return true;
            return false;
        }
    }
}
