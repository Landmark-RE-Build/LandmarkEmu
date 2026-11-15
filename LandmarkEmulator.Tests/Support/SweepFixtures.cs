namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// The fourth kind of body the sub-sweep golden feeds (Handlers/SubSweepGoldenTests.cs; docs/refactor-plan.md, step
    /// 1b-sweep): the well-formed bodies the existing tests already send for a sub, so the sweep reaches past the length
    /// checks that the three canned bodies (empty, 64 zero bytes, 64 × 0xFF) stop at.
    ///
    /// <para>Each fixture names the test it comes from. The bytes are written out here with the client's numbers
    /// (sub-opcodes, containers, slots) as literals, not with the server's constants or message writers: the sweep's
    /// input must stay the same while the rework renames those constants and replaces the writers. Where a test sent an
    /// id of its own world (an item it had made, a goal it had defined), the fixture uses the matching id of the sweep's
    /// world instead (<see cref="SweepRecorder.SenderItem"/>), or keeps the test's number when nothing in the sweep's
    /// world has that id (then the body still has the test's shape, which is what it is here for).</para>
    ///
    /// <para>Adding a fixture changes the sweep golden of its family: re-record that golden in the same commit
    /// (LandmarkEmulator.Tests/Golden/README.md).</para>
    /// </summary>
    public static class SweepFixtures
    {
        /// <summary>One fixture: the family's base, its sub (null for a family without one), a short name for the
        /// golden line, and the body after the sub bytes.</summary>
        public sealed record Fixture(ushort Family, long? Sub, string Name, byte[] Body);

        /// <summary>Every fixture, in a fixed order (the order of the golden lines of each sub).</summary>
        public static readonly IReadOnlyList<Fixture> All = Build();

        /// <summary>The fixtures for one (family, sub).</summary>
        public static IEnumerable<Fixture> For(ushort family, long? sub) => All.Where(f => f.Family == family && f.Sub == sub);

        /// <summary>A little-endian byte builder, the client's primitive forms (strings: u32 byte length + UTF-8).</summary>
        private sealed class Bytes
        {
            private readonly List<byte> data = new();
            public Bytes U8(byte v) { data.Add(v); return this; }
            public Bytes U16(ushort v) { data.AddRange(BitConverter.GetBytes(v)); return this; }
            public Bytes U32(uint v) { data.AddRange(BitConverter.GetBytes(v)); return this; }
            public Bytes I32(int v) { data.AddRange(BitConverter.GetBytes(v)); return this; }
            public Bytes U64(ulong v) { data.AddRange(BitConverter.GetBytes(v)); return this; }
            public Bytes F32(float v) { data.AddRange(BitConverter.GetBytes(v)); return this; }
            public Bytes Str(string v) { byte[] s = Encoding.UTF8.GetBytes(v); U32((uint)s.Length); data.AddRange(s); return this; }
            public Bytes Raw(params byte[] v) { data.AddRange(v); return this; }
            public byte[] Done() => data.ToArray();
        }

        private static Bytes B() => new();

        private static List<Fixture> Build()
        {
            ulong item = SweepRecorder.SenderItem;
            ulong self = SweepRecorder.SenderGuid;
            var all = new List<Fixture>();
            void Add(ushort family, long? sub, string name, byte[] body) => all.Add(new Fixture(family, sub, name, body));

            // ---- Chat 0x13 (u16 sub). Framework/DeterminismTests: a say line, sub 1: u16 kind 0, u16 channel 0 (Say),
            // u64 target 0, u64 0, two empty name blocks (u32 × 3, two strings), the text.
            Bytes say = B().U16(0).U16(0).U64(0).U64(0);
            for (int i = 0; i < 2; i++)
                say.U32(0).U32(0).U32(0).Str("").Str("");
            Add(0x13, 0x01, "say", say.Str("hello Bravo").Done());

            // ---- Command 0x1E (u16 sub). Framework/DeterminismTests: /random 1-1000, sub 0x5B {u32 min, u32 max, u64 0, u32 1}.
            Add(0x1E, 0x5B, "random-roll", B().U32(1).U32(1000).U64(0).U32(1).Done());

            // ---- PlayerUpdate 0x26 (u32 sub). Rules/PlayerLoginGoldenTests: FullCharacterDataRequest, sub 0x5E {u64 guid}:
            // the client asks for the full character of a player it was shown (here the observer).
            Add(0x26, 0x5E, "full-character-request", B().U64(SweepRecorder.ObserverGuid).Done());
            // Rules/LoginIntroductionRuleTests, RezoneIntroductionRuleTests, StreamHoldRuleTests,
            // Harness/FakeWorldWireTests: Loading, sub 0x6C {u8 state}: 1 a screen comes up, 0 it goes down.
            Add(0x26, 0x6C, "loading-up", new byte[] { 1 });
            Add(0x26, 0x6C, "loading-down", new byte[] { 0 });

            // ---- Inventory 0x2D (u16 sub). Rules/AutoResupplyRuleTests: auto-resupply toggle, sub 0x0D {u64 item, u8 on};
            // Harness/FakeWorldWireTests: the same sub with nine zero bytes (no such item).
            Add(0x2D, 0x0D, "resupply-on", B().U64(item).U8(1).Done());
            Add(0x2D, 0x0D, "resupply-off", B().U64(item).U8(0).Done());
            Add(0x2D, 0x0D, "resupply-zero9", new byte[9]);
            // Rules/RightClickHotbarRuleTests: TransferItem, sub 0x16 {u32 1, u32 to container, u32 to slot, u32 1,
            // u32 from container, u32 from slot, u64 item, u32 0xFFFFFFFF, u8 swap}; containers: 0 bag, 2 equipped.
            Add(0x2D, 0x16, "right-click", B().U32(1).U32(2).U32(uint.MaxValue).U32(1).U32(0).U32(uint.MaxValue)
                .U64(item).U32(uint.MaxValue).U8(0).Done());
            Add(0x2D, 0x16, "unequip-swap", B().U32(1).U32(0).U32(uint.MaxValue).U32(1).U32(2).U32(2)
                .U64(item).U32(uint.MaxValue).U8(1).Done());

            // ---- KeepAlive 0x63 (no sub). Framework/DeterminismTests, Harness/FakeWorldWireTests: {u32 client time}.
            Add(0x63, null, "keep-alive-2000", B().U32(2000).Done());
            Add(0x63, null, "keep-alive-5000", B().U32(5000).Done());

            // ---- Achievement 0x92 (u8 sub). Rules/AchievementTrackerRuleTests: tracker update, sub 0x0C {u32 0 (no
            // records), u32 n, n × u32 goal, u32 removed}, with the test's goal numbers.
            Add(0x92, 0x0C, "track-goal", B().U32(0).U32(1).U32(990_728).U32(0).Done());
            Add(0x92, 0x0C, "untrack-goal", B().U32(0).U32(1).U32(990_728).U32(1).Done());
            Add(0x92, 0x0C, "track-two", B().U32(0).U32(2).U32(990_306).U32(990_728).U32(0).Done());

            // ---- ActionManager 0x9A (u8 sub). Rules/RightClickHotbarRuleTests: SetSlot, sub 2 {u32 bar 1, u32 slot 3,
            // u32 type 2 (an item), u64 item}.
            Add(0x9A, 0x02, "set-slot-item", B().U32(1).U32(3).U32(2).U64(item).Done());

            // ---- Target 0xB5 (u16 sub). Rules/TreeHealthTests: sub 2 {u64 target, u32 slot}, sub 3 {u32 slot}; slot 9 is
            // the harvest target slot.
            Add(0xB5, 0x02, "target-slot8", B().U64(0x5000_0000_0000_0043ul).U32(8).Done());
            Add(0xB5, 0x02, "target-slot9", B().U64(0x5000_0000_0000_0043ul).U32(9).Done());
            Add(0xB5, 0x03, "clear-slot9", B().U32(9).Done());
            Add(0xB5, 0x03, "clear-slot3", B().U32(3).Done());

            // ---- Synchronization 0xC3 (no sub). Framework/DeterminismTests: a clock-sync request {u64 client send time,
            // u64, u64 client time, u64, u64, u64, bool reply}.
            Add(0xC3, null, "sync-request", B().U64(1).U64(0).U64(1).U64(0).U64(0).U64(0).U8(0).Done());

            // ---- ClientPcData 0xDD (u8 sub). Rules/InventoryFilterRuleTests: SetSpeechPack, sub 1 {u32 pack 5}; a filter
            // update, sub 4 {u32 id, str name, str filter, u32 op (0 add / update, 1 remove)}, and an unreadable one.
            Add(0xDD, 0x01, "speech-pack5", B().U32(5).Done());
            Add(0xDD, 0x04, "filter-add", B().U32(1).Str("Ores").Str("3,4").U32(0).Done());
            Add(0xDD, 0x04, "filter-add-second", B().U32(2).Str("Wood").Str("5").U32(0).Done());
            Add(0xDD, 0x04, "filter-remove", B().U32(1).Str("Ores").Str("3,4").U32(1).Done());
            Add(0xDD, 0x04, "filter-unreadable", new byte[] { 0x01, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0x00, 0x00 });

            // ---- VoxelConstruction 0xF4 (u8 sub). Rules/SelectionDeleteTests: a selection-area request, sub 2, deleting
            // (action 2) a 5 × 4 × 1 box at (10, 5, 20) of one cell (level 2, x 3000, y 1000, z 3000), with that cell's
            // layer versions before and after the client's erase.
            const ulong cell = 0x2000_BB83_E800_0BB8;   // level << 60 | x << 36 | (y · 64) << 18 | z
            Add(0xF4, 0x02, "selection-delete", Selection(2, cell, (10, 5, 20), (5, 4, 1), cell));
            // The same tests: the box with the cell next to it listed too (the client's one-voxel margin, z 3001), the
            // whole 5 × 5 × 1 wall, an action the server does not know (9), and a 1 × 1 × 1 box listing 1,100 cells
            // (x 3000 to 4099 at y 1000, z 3000).
            Add(0xF4, 0x02, "selection-delete-margin", Selection(2, cell, (10, 5, 20), (5, 4, 1), cell, 0x2000_BB83_E800_0BB9));
            Add(0xF4, 0x02, "selection-delete-wall", Selection(2, cell, (10, 5, 20), (5, 5, 1), cell));
            Add(0xF4, 0x02, "selection-action9", Selection(9, cell, (10, 5, 20), (5, 5, 1), cell));
            Add(0xF4, 0x02, "selection-delete-1100-cells", Selection(2, cell, (0, 0, 0), (1, 1, 1),
                Enumerable.Range(0, 1100).Select(i => 0x2000_0000_0000_0000ul | (3000ul + (uint)i) << 36 | 0x0000_0000_E800_0BB8ul).ToArray()));
            // Rules/SelectionOffsetTests: a 4 × 3 × 2 box at (10, 5, 20) of a cell near the landscape's origin (level 2,
            // x 159900, y 130, z 159800), copied (action 0, no cells listed) and deleted (action 2, that cell listed).
            const ulong originCell = 0x2027_09C0_8202_7038;
            Add(0xF4, 0x02, "selection-copy-origin-cell", Selection(0, originCell, (10, 5, 20), (4, 3, 2)));
            Add(0xF4, 0x02, "selection-delete-origin-cell", Selection(2, originCell, (10, 5, 20), (4, 3, 2), originCell));

            // ---- HeroicMovement 0x105 (u8 sub). Rules/ObserverSyncRuleTests: {u8 sub, u64 own guid, body}; sub 2 heroic
            // movement on / off {u8}, sub 1 fire the grappling hook {41 bytes}, sub 4 end the grapple {}, sub 3 a
            // swimming update {u8 flags, f32 depth}.
            Add(0x105, 0x02, "heroic-on", B().U64(self).U8(1).Done());
            Add(0x105, 0x02, "heroic-off", B().U64(self).U8(0).Done());
            Add(0x105, 0x01, "grapple-fire", B().U64(self).Raw(new byte[41]).Done());
            Add(0x105, 0x04, "grapple-end", B().U64(self).Done());
            Add(0x105, 0x03, "swim-depth", B().U64(self).U8(0).F32(0.5f).Done());
            return all;
        }

        /// <summary>
        /// ClientSelectionAreaRequest (VoxelConstruction 0xF4 sub 2) as the selection tests write it: u8 0xFF, u32
        /// action, u64 cell, u32 × 3 origin, u32 × 3 size, u32 0 props, the identity rotation (16 × i32), u32 0 material
        /// map, u64 0 design, an empty name, u64 0 claim, the listed cells (u64 cell, u32 0x1111 layer version before and
        /// u32 0x2222 after), u32 0 blocks, u32 1 paste mode, u8 0, an empty string, u8 0.
        /// </summary>
        private static byte[] Selection(uint action, ulong cell, (uint X, uint Y, uint Z) at, (uint X, uint Y, uint Z) size,
            params ulong[] cells)
        {
            Bytes b = B().U8(0xFF).U32(action).U64(cell).U32(at.X).U32(at.Y).U32(at.Z).U32(size.X).U32(size.Y).U32(size.Z).U32(0);
            for (int i = 0; i < 16; i++)
                b.I32(i % 5 == 0 ? 1 : 0);                               // identity rotation
            b.U32(0).U64(0).Str("").U64(0).U32((uint)cells.Length);
            foreach (ulong c in cells)
                b.U64(c).U32(0x1111).U32(0x2222);
            return b.U32(0).U32(1).U8(0).Str("").U8(0).Done();
        }
    }
}
