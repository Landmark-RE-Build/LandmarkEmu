namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Movement updates as the client sends them on the gateway's PositionUpdate channel, for the player goldens
    /// (Rules/Player*GoldenTests.cs). No captured frames are in the repository, so these are built from the layout the
    /// server reads (Protocol/Movement/MovementFrame.cs, docs/protocol.md 4.3): a type byte, five header bytes (a u32 the client
    /// counts up and a byte; the server copies them), then values packed as the client's "signed int with 2-bit length"
    /// (bit 0 the sign, bits 1-2 the number of extra bytes, the magnitude shifted left 3; little endian) and divided by
    /// 10^precision:
    /// <list type="bullet">
    ///   <item>type 0, the full body: position (3 × p2), rotation (4 × p5), velocity (3 × p5), two groups of 4 × p2,
    ///     1 × p1, 1 × p5 (20 values), the movement state word (2-bit length: bits 0-1 the extra bytes, the value
    ///     shifted left 2), and a trailing word (0 here);</item>
    ///   <item>type 1: the state word alone;</item>
    ///   <item>type 2: position (3 × p2) and velocity (3 × p5);</item>
    ///   <item>type 3: rotation (4 × p5) and 4 × p2.</item>
    /// </list>
    /// The header's counter is <paramref name="sequence"/> in each builder, so frames differ even when they carry the same
    /// values (the relay keeps only the newest body of each type per mover until the next flush).
    /// </summary>
    public static class PlayerGoldenFrames
    {
        /// <summary>State bits: always set (0x1), not moving (0x40), on the ground (0x400).</summary>
        public const uint OnGround = 0x1 | 0x40 | 0x400;

        /// <summary>State bits: always set, on the ground, movement input held (0x4000).</summary>
        public const uint Walking = 0x1 | 0x400 | 0x4000;

        /// <summary>State bits: always set, jumping (0x10).</summary>
        public const uint Jumping = 0x1 | 0x10;

        /// <summary>State bits: always set, not moving, on the ground, sitting (0x2000000, MovementFrame.SittingState).</summary>
        public const uint Sitting = OnGround | 0x2000000;

        public static byte[] Full(Vector3 position, Quaternion rotation, Vector3 velocity, uint state, uint sequence = 1)
        {
            List<byte> bytes = Header(0x00, sequence);
            Packed(bytes, position, 100f);
            Packed(bytes, rotation.X, 100_000f);
            Packed(bytes, rotation.Y, 100_000f);
            Packed(bytes, rotation.Z, 100_000f);
            Packed(bytes, rotation.W, 100_000f);
            Packed(bytes, velocity, 100_000f);
            foreach (float v in new[] { 0.5f, -0.25f, 1f, 0f, 0f, 0f, 0f, 2.75f })
                Packed(bytes, v, 100f);
            Packed(bytes, 1.5f, 10f);
            Packed(bytes, 0.125f, 100_000f);
            Word(bytes, state);
            Word(bytes, 0);
            return bytes.ToArray();
        }

        public static byte[] State(uint state, uint sequence = 1)
        {
            List<byte> bytes = Header(0x01, sequence);
            Word(bytes, state);
            return bytes.ToArray();
        }

        public static byte[] Move(Vector3 position, Vector3 velocity, uint sequence = 1)
        {
            List<byte> bytes = Header(0x02, sequence);
            Packed(bytes, position, 100f);
            Packed(bytes, velocity, 100_000f);
            return bytes.ToArray();
        }

        public static byte[] Turn(Quaternion rotation, uint sequence = 1)
        {
            List<byte> bytes = Header(0x03, sequence);
            Packed(bytes, rotation.X, 100_000f);
            Packed(bytes, rotation.Y, 100_000f);
            Packed(bytes, rotation.Z, 100_000f);
            Packed(bytes, rotation.W, 100_000f);
            foreach (float v in new[] { 0f, 0.5f, 0f, 1f })
                Packed(bytes, v, 100f);
            return bytes.ToArray();
        }

        private static List<byte> Header(byte type, uint sequence)
        {
            var bytes = new List<byte> { type };
            bytes.AddRange(BitConverter.GetBytes(sequence));
            bytes.Add(0);
            return bytes;
        }

        private static void Packed(List<byte> bytes, Vector3 v, float scale)
        {
            Packed(bytes, v.X, scale);
            Packed(bytes, v.Y, scale);
            Packed(bytes, v.Z, scale);
        }

        private static void Packed(List<byte> bytes, float value, float scale)
        {
            int scaled = (int)MathF.Round(value * scale);
            uint magnitude = (uint)Math.Abs(scaled);
            int extra = magnitude < 1u << 5 ? 0 : magnitude < 1u << 13 ? 1 : magnitude < 1u << 21 ? 2 : 3;
            uint raw = magnitude << 3 | (uint)extra << 1 | (scaled < 0 ? 1u : 0u);
            for (int i = 0; i <= extra; i++)
                bytes.Add((byte)(raw >> (8 * i)));
        }

        /// <summary>A 2-bit-length unsigned word: bits 0-1 the extra byte count, the value shifted left 2.</summary>
        private static void Word(List<byte> bytes, uint value)
        {
            int extra = value < 1u << 6 ? 0 : value < 1u << 14 ? 1 : value < 1u << 22 ? 2 : 3;
            uint raw = value << 2 | (uint)extra;
            for (int i = 0; i <= extra; i++)
                bytes.Add((byte)(raw >> (8 * i)));
        }
    }
}
