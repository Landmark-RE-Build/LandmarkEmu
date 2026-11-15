// PacketLayoutTests.L5.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L5 lane (Items and production) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        [Fact]
        public void ActionBarSlot_BarSlotTypeValue()
            => Assert.Equal(new Layout().U32(1).U32(2).U32(3).U64(4).ToArray(),
                Wire.Write(new ActionManagerUpdateSlot { BarId = 1, SlotId = 2, Type = 3, Value = 4 }));

        /// <summary>
        /// Inventory 0x12 ItemTooltipReply, 0.695 reader FUN_142f17070 → item record FUN_142f17a30 [P]: (after the u16 sub)
        /// bool, bool, then the record: 5 × u32 (+0x00..+0x10), four u32 lists (+0x18 / +0x30 / +0x48 / +0x60), the blob (+0x180),
        /// 3 × u32 (+0xf4..+0xfc), u64 guid +0x100, u32 +0x114, u32 +0x118, the stat list (+0xa8), u64 +0x108, u32 +0x110,
        /// **u64 +0x120 FraudTimer** (→ ItemTooltipInfo +0x178, FUN_143763a20; Lua "FraudTimer", FUN_143768120), u8 +0x128,
        /// str +0x130, … The FraudTimer is Unix seconds (the tooltip's os_difftime(FraudTimer, os_time()), L184).
        /// </summary>
        [Fact]
        public void ItemTooltipReply_FraudTimerIsTheU64AfterTheStats()
        {
            var definition = new LandmarkEmulator.WorldServer.Game.Inventory.ItemDefinitionManager.ItemDefinition
            {
                Id = 987654, NameId = 11, DescriptionId = 12, ImageSetId = 13, RawData = new byte[] { 0xAA, 0xBB }
            };
            const ulong fraud = 1_800_000_000ul;
            byte[] body = Wire.Write(InventoryTooltipReply.Of(false, true, ItemTooltips.Of(definition), 0x1122334455667788ul, fraud));
            Layout Head(bool byDefinition) => new Layout().Bool(byDefinition).Bool(true)
                .U32(11).U32(12).U32(13).U32(0).U32(987654)
                .U32(0).U32(0).U32(0).U32(0)                          // categories, 2nd list, 3rd list, keywords
                .U32(3).U8(1).Raw(0xAA, 0xBB)                          // blob: "has definition" + definition
                .U32(0).U32(0).U32(0).U64(byDefinition ? 0ul : 0x1122334455667788ul).U32(0).U32(0)
                .U32(0)                                                 // stats
                .U64(0).U32(0);                                         // +0x108, +0x110
            byte[] Tail(Layout head, ulong timer) => head
                .U64(timer)                                             // +0x120 FraudTimer
                .U8(0).Str("").U32(0).U32(0).U32(0).U8(0).Bool(false).Str("").Str("").U32(0)
                .U32(0)                                                 // related items
                .U32(0).ToArray();                                      // tooltip flags
            Assert.Equal(Tail(Head(false), fraud), body);
            // A definition tooltip has no instance, so never a timer.
            Assert.Equal(Tail(Head(true), 0ul), Wire.Write(InventoryTooltipReply.Of(true, true, ItemTooltips.Of(definition), 0, fraud)));
        }

        /// <summary>FraudTimer = Unix seconds of TradeableAfter while it is ahead; 0 when tradeable (no "Tradable in" line).</summary>
        [Fact]
        public void ItemTooltipReply_FraudTimerOf()
        {
            var now = new DateTime(2026, 10, 18, 12, 0, 0, DateTimeKind.Utc);
            DateTime after = now.AddHours(12);
            Assert.Equal((ulong)new DateTimeOffset(after).ToUnixTimeSeconds(), InventoryTooltipReply.FraudTimerOf(after, now));
            Assert.Equal(1_792_368_000ul, InventoryTooltipReply.FraudTimerOf(after, now));
            Assert.Equal(0ul, InventoryTooltipReply.FraudTimerOf(now.AddSeconds(-1), now));
            Assert.Equal(0ul, InventoryTooltipReply.FraudTimerOf(now, now));
            Assert.Equal(0ul, InventoryTooltipReply.FraudTimerOf(null, now));
        }

        /// <summary>
        /// (Moved here from L1b's ServerNoticeLayoutTests at the Phase 4 core-unblock: Crafting is L5's.)
        /// RecipePacketZoneCraftingWindow 0x42/0x24 (reader FUN_142f300e0): u32 sub 0x24, u32 (+0x18), bool (+0x1c; false
        /// closes the window). The server sends the model (<see cref="RecipeZoneCraftingWindow"/>, Crafting.CloseWindow);
        /// until the family's move a hand-built body (Crafting.CraftingWindowBody) was pinned here.
        /// </summary>
        [Fact]
        public void ZoneCraftingWindow_SubStationBool()
        {
            Assert.Equal(new byte[] { 0x42, 0x00 }, ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.RecipeBase));
            Assert.Equal(new Layout().Raw(0x42, 0x00).U32(0x24).U32(12).Bool(false).ToArray(),
                LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(new RecipeZoneCraftingWindow { Station = 12, Refresh = false }));
        }
    }
}
