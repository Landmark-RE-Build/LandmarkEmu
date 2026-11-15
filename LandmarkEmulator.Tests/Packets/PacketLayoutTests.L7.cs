// PacketLayoutTests.L7.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L7 lane (Construction) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        /// <summary>
        /// TerrainCell is a u32-sub family (docs 1.3): the legacy enum carried 2 sub bytes and the body the other 2; the
        /// new-form header writes the whole u32 sub, so the model's body is only the cell list, and the wire packet is the
        /// legacy one (Golden/Packets/TerrainCell pins the whole packets).
        /// </summary>
        [Fact]
        public void TerrainCellUpToDateCells_WritesTheSubThenCellList()
        {
            var cells = new TerrainCellUpToDateCells();
            cells.CellIds.Add(0xAABB);
            Assert.Equal(new Layout().U32(1).U64(0xAABB).ToArray(), Wire.Write(cells));
        }

        /// <summary>
        /// TerrainCell 7 CellBlockDamage and 0xC ZoneProcessingComplete: the models write what the Environment Server's
        /// TerrainStore.BuildBlockDamage / BuildProcessingComplete bodies hold after the sub's high half, so the dev
        /// commands that enqueue those bodies (L12's DevCommands.Debug) can send the models instead and the wire stays the
        /// same.
        /// </summary>
        [Fact]
        public void TerrainCellBlockEvent_ModelsWriteTheEnvironmentServersBodies()
        {
            ulong cell = TerrainStore.CellId(TerrainEdits.Level, 3000, 1000, 3000), other = TerrainStore.CellId(TerrainEdits.Level, 3001, 1000, 3000);
            var cells = new[]
            {
                (cell, (IReadOnlyCollection<(ushort, byte)>)new[] { ((ushort)0, (byte)0), ((ushort)7, (byte)55) }),
                (other, (IReadOnlyCollection<(ushort, byte)>)Array.Empty<(ushort, byte)>()),
            };
            Assert.Equal(TerrainCellBodies.WithoutHighHalf(TerrainStore.BuildBlockDamage(cells, 0x1234_5678_9ABCul)),
                Wire.Write(TerrainCellCellBlockDamage.Of(cells, 0x1234_5678_9ABCul)));
            Assert.Equal(TerrainCellBodies.WithoutHighHalf(TerrainStore.BuildProcessingComplete(0x1234_5678_9ABCul)),
                Wire.Write(new TerrainCellZoneProcessingComplete { Transaction = 0x1234_5678_9ABCul }));
        }

        /// <summary>
        /// PaletteBase 0xF5 sub 5 PaletteUpdate with a saved slot: the entry layout Game/Construction/Palettes.Send wrote by
        /// hand before the model (u32 slot key = the slot, u32 slot, u32 type, u64 value), which the family golden cannot
        /// reach without a database row.
        /// </summary>
        [Fact]
        public void PaletteUpdate_WritesEachSlotAsTheServerDid()
        {
            var update = new PaletteUpdate
            {
                Name = "Palette",
                PaletteId = 0x5041_0000_0000_0007,
                Entries = { new PaletteEntry { SlotKey = 5, Slot = 5, Type = 2, Value = 0x55 } },
            };
            Assert.Equal(new Layout().Str("Palette").U64(0x5041_0000_0000_0007).U32(1).U32(5).U32(5).U32(2).U64(0x55)
                .Bool(false).U32(0).ToArray(), Wire.Write(update));
        }
    }
}
