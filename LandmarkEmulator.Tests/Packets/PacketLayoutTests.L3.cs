// PacketLayoutTests.L3.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L3 lane (Fixtures) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        /// <summary>docs/protocol.md 4.1: reply entries {u64 guid, u32 type, 4 × u32, u32, f32, f32 range, u8}.</summary>
        [Fact]
        public void InteractionInfoReply_Entries()
        {
            var reply = new PlayerUpdateInteractionInfoReply();
            reply.Entries.Add(new PlayerUpdateInteractionInfoReply.Entry { Guid = 7, Type = PlayerUpdateInteractionInfoReply.Interactable,
                CursorInReach = 10, CursorOutOfReach = 11, OtherCursorInReach = 10, OtherCursorOutOfReach = 11, Range = 5f, Outline = true });
            Assert.Equal(new Layout().U32(1).U64(7).U32(3).U32(10).U32(11).U32(10).U32(11).U32(0).F32(-1f).F32(5f).Bool(true).ToArray(),
                Wire.Write(reply));
        }

        /// <summary>
        /// Moving platforms (L186): 1000 ms updates on a leg whose two stops have the same turn (q or −q), 500 ms on a
        /// turning leg (the client extrapolates position with no limit, rotation only from angular velocity, which is 0).
        /// </summary>
        [Fact]
        public void PlatformSendInterval_StraightLegsAreSentHalfAsOften()
        {
            Quaternion a = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.7f);
            Assert.Equal(TimeSpan.FromMilliseconds(1000), Props.PlatformSendIntervalBetween(a, a));
            Assert.Equal(TimeSpan.FromMilliseconds(1000), Props.PlatformSendIntervalBetween(a, Quaternion.Negate(a)));
            Assert.Equal(TimeSpan.FromMilliseconds(1000), Props.PlatformSendIntervalBetween(Quaternion.Identity, Quaternion.Identity));
            Assert.Equal(TimeSpan.FromMilliseconds(500), Props.PlatformSendIntervalBetween(a, Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.72f)));
            Assert.Equal(TimeSpan.FromMilliseconds(500), Props.PlatformSendIntervalBetween(Quaternion.Identity, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2)));
        }

        /// <summary>
        /// ChestBase 0xFF sub 4 (Phase 4 lane L3): the item block carries its own byte length, {u32 n} for an empty
        /// chest, and a chest that is not placed answers AccessDenied with owner 0.
        /// </summary>
        [Fact]
        public void ChestInventoryListResponse_EmptyChest()
        {
            var refused = new ChestInventoryListResponse { Result = ChestInventoryListResponse.AccessDenied, Chest = 9, Inventory = 9 };
            Assert.Equal(new Layout().U32(4).U64(0).U64(9).U64(9).U32(0).U32(0).Bool(false).U32(4).U32(0).ToArray(), Wire.Write(refused));
        }

        /// <summary>
        /// LootPinataBase 0xFB has a u8 sub (docs/protocol.md 1.3): the family table's width, which the dispatcher reads
        /// since the legacy LootPinataRequest (a SubRequest8, which had a row in the old SubWidths table) was retired.
        /// </summary>
        [Fact]
        public void LootPinataFamily_HasAU8Sub()
        {
            Assert.Equal(SubWidth.U8, ZoneFamilies.All[ZoneBase.LootPinata].Width);
            Assert.Equal(new byte[] { 0xFB, 0x00, 0x05 }, ZoneFamilies.All[ZoneBase.LootPinata].Header(5));
        }

        /// <summary>
        /// PropBase 0xED has a u8 sub (docs/protocol.md 1.3): the family table's width, which the dispatcher reads since
        /// the legacy PropRequest (a SubRequest8, which had a row in the old SubWidths table) was retired.
        /// </summary>
        [Fact]
        public void PropFamily_HasAU8Sub()
        {
            Assert.Equal(SubWidth.U8, ZoneFamilies.All[ZoneBase.Prop].Width);
            Assert.Equal(new byte[] { 0xED, 0x00, 0x02 }, ZoneFamilies.All[ZoneBase.Prop].Header(2));
        }

        /// <summary>
        /// PlayerUpdate 0x26 sub 0x73 SetEnabled from the client (wave D1): {u64 entity, bool enabled} read when the body
        /// has both, the rest (or the whole of a shorter body) the Tail, so every body reads whole, as the legacy raw
        /// request did; and the dispatcher hands each to the model.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(8)]
        [InlineData(9)]
        [InlineData(13)]
        public void SetEnabledFromClient_ReadsTheWholeBody(int length)
        {
            byte[] body = new Layout().U64(0x1122334455667788).Bool(true).U32(0xA1B2C3D4).ToArray()[..length];
            Assert.True(ZoneMessage.TryRead(body, out PlayerUpdateSetEnabledFromClient m));
            Assert.Equal(length < 9, m.Truncated);
            Assert.Equal(length < 9 ? 0x0ul : 0x1122334455667788ul, m.Entity);
            Assert.Equal(length >= 9, m.Enabled);
            Assert.Equal(length < 9 ? body : body[9..], m.Tail);
            Assert.Equal(body, Wire.Write(m));
            Assert.NotEmpty(ZoneWire.Of<PlayerUpdateSetEnabledFromClient>(body));   // throws unless the dispatcher reads it as the model
        }
    }
}
