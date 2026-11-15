// PacketLayoutTests.cs: exact byte layouts of packet bodies (main file of the partial class; the lanes' tests are in
// PacketLayoutTests.<Lane>.cs, split out unchanged in the pre-Phase-4 fixups).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Exact byte layouts of packet bodies against the [P] layouts in the code comments and docs/protocol.md (the client's
    /// readers). Each expected layout is built field by field from the reader's description, not from the writer.
    /// <para>One part file per lane (<c>PacketLayoutTests.&lt;Lane&gt;.cs</c>) holds the tests of the packets that lane
    /// owns; this file keeps the core chain's (movement) and the cross-family sub-width theory.</para>
    /// </summary>
    public partial class PacketLayoutTests
    {
        /// <summary>
        /// docs/protocol.md 4.3: Position 0x7F is the 2-bit transient id, the movement body, then 4 floats (scale; the
        /// client defaults them to 1).
        /// </summary>
        [Fact]
        public void PlayerUpdatePosition_IdBodyAndFourFloats()
        {
            byte[] movement = { 0, 1, 2, 3 };
            Assert.Equal(new Layout().Packed(300).Raw(movement).F32(1f).F32(1f).F32(1f).F32(1f).ToArray(),
                Wire.Write(new PlayerUpdatePosition { TransientId = 300, Movement = movement }));
        }

        /// <summary>
        /// The new-form model (step W3.3) goes out with the header the legacy opcode had (7F 00: no sub, no size in front),
        /// as MovementFanout's one-to-many packet writes it, and reads back: the body's end comes from its layout.
        /// </summary>
        [Fact]
        public void PlayerUpdatePosition_KeepsItsHeader_AndReadsBack()
        {
            byte[] movement = MovementFrame.Full(9, new Vector3(1f, 2f, 3f), Quaternion.Identity, Vector3.Zero).Bytes;
            ZonePacket packet = ZonePacket.Of(new PlayerUpdatePosition { TransientId = 300, Movement = movement });
            Assert.Equal(ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.PlayerUpdatePosition), packet.Header);
            Assert.Equal(ZoneMessageOpcode.PlayerUpdatePosition, packet.Opcode);
            Assert.Equal(new Layout().Packed(300).Raw(movement).F32(1f).F32(1f).F32(1f).F32(1f).ToArray(), packet.Data);
            (PlayerUpdatePosition read, uint left) = Wire.Read<PlayerUpdatePosition>(packet.Data);
            Assert.Equal(0u, left);
            Assert.Equal(300u, read.TransientId);
            Assert.Equal(movement, read.Movement);
            Assert.Equal(Vector4.One, read.Scale);
        }

        /// <summary>
        /// L179: each mover's queued bodies go out oldest first by the u32 time after the type byte, whatever order they
        /// were queued in; movers keep their first-queued order; a u32 wrap inside a tick still sorts right.
        /// </summary>
        [Fact]
        public void MovementFanout_InTimeOrder_SortsEachMoversBodiesByTime()
        {
            static byte[] Body(byte type, uint time) => new Layout().U8(type).U32(time).U8(1).ToArray();
            var pending = new Dictionary<(uint, byte), byte[]>
            {
                [(7, 2)] = Body(2, 1030),          // a position-only body queued first…
                [(9, 0)] = Body(0, 500),
                [(7, 0)] = Body(0, 1000),          // …then the older full one of the same mover
                [(8, 2)] = Body(2, 5),             // after the wrap
                [(8, 0)] = Body(0, uint.MaxValue - 10),
            };
            var order = LandmarkEmulator.WorldServer.Network.MovementFanout.InTimeOrder(pending, m => m)
                .Select(i => (i.Key.Item1, i.Key.Item2)).ToArray();
            Assert.Equal(new (uint, byte)[] { (7, 0), (7, 2), (9, 0), (8, 0), (8, 2) }, order);
            Assert.Equal(1030u, MovementFrame.TimeOf(Body(2, 1030)));
            Assert.Equal(0u, MovementFrame.TimeOf(new byte[] { 2, 1 }));
        }
    }
}
