// MovementPacking.cs: the packed integers of a movement body (rewrite step W3.3, docs/refactor-plan.md "Packet models":
// the PositionUpdate channel's frame codec). Span-based and allocation-free; MovementFrame uses them.
namespace LandmarkEmulator.Protocol.Movement
{
    /// <summary>
    /// The two packed integers of a movement body, as the 0.695 client reads them [P]:
    /// <list type="bullet">
    /// <item>signed int with 2-bit length: bit 0 of the first byte is the sign, bits 1-2 the number of extra bytes
    /// (0-3), the little-endian value shifted right by 3 is the magnitude; a value divided by 10^precision is a float;</item>
    /// <item>unsigned int with 2-bit length (the movement state word): bits 0-1 the number of extra bytes, the
    /// little-endian value shifted right by 2.</item>
    /// </list>
    /// </summary>
    public static class MovementPacking
    {
        /// <summary>The most bytes one packed integer takes (the first byte and three extra).</summary>
        public const int MaxLength = 4;

        /// <summary>
        /// Reads a signed int with 2-bit length at <paramref name="offset"/> and moves past it; false (offset unchanged)
        /// when the data ends first.
        /// </summary>
        public static bool TryReadSigned(ReadOnlySpan<byte> data, ref int offset, out int value)
        {
            value = 0;
            if (offset >= data.Length)
                return false;

            int first = data[offset];
            int extra = (first >> 1) & 3;
            if (offset + extra >= data.Length)
                return false;

            uint raw = (uint)first;
            for (int i = 0; i < extra; i++)
                raw |= (uint)data[offset + 1 + i] << (8 * (i + 1));

            value = (int)(raw >> 3);
            if ((first & 1) != 0)
                value = -value;

            offset += extra + 1;
            return true;
        }

        /// <summary>A signed int with 2-bit length divided by 10^<paramref name="precision"/>; false when the data ends first.</summary>
        public static bool TryReadFloat(ReadOnlySpan<byte> data, ref int offset, int precision, out float value)
        {
            value = 0f;
            if (!TryReadSigned(data, ref offset, out int raw))
                return false;

            value = raw / MathF.Pow(10f, precision);
            return true;
        }

        /// <summary>Three floats of the same precision (a position or a velocity).</summary>
        public static bool TryReadVector3(ReadOnlySpan<byte> data, ref int offset, int precision, out Vector3 value)
        {
            value = default;
            if (!TryReadFloat(data, ref offset, precision, out float x)
                || !TryReadFloat(data, ref offset, precision, out float y)
                || !TryReadFloat(data, ref offset, precision, out float z))
                return false;

            value = new Vector3(x, y, z);
            return true;
        }

        /// <summary>A rotation: x, y, z, w at precision 5.</summary>
        public static bool TryReadQuaternion(ReadOnlySpan<byte> data, ref int offset, out Quaternion value)
        {
            value = default;
            if (!TryReadFloat(data, ref offset, 5, out float x)
                || !TryReadFloat(data, ref offset, 5, out float y)
                || !TryReadFloat(data, ref offset, 5, out float z)
                || !TryReadFloat(data, ref offset, 5, out float w))
                return false;

            value = new Quaternion(x, y, z, w);
            return true;
        }

        /// <summary>
        /// Reads an unsigned int with 2-bit length at <paramref name="offset"/> and moves past it; false (offset
        /// unchanged) when the data ends first.
        /// </summary>
        public static bool TryReadUnsigned(ReadOnlySpan<byte> data, ref int offset, out uint value)
        {
            value = 0;
            if (offset >= data.Length)
                return false;
            int extra = data[offset] & 3;
            if (offset + extra >= data.Length)
                return false;
            uint raw = 0;
            for (int i = 0; i <= extra; i++)
                raw |= (uint)data[offset + i] << (8 * i);
            value = raw >> 2;
            offset += extra + 1;
            return true;
        }

        /// <summary>The length of the packed integer that starts with <paramref name="first"/>: signed (bits 1-2) or unsigned (bits 0-1).</summary>
        public static int LengthOf(byte first, bool signed) => 1 + (signed ? (first >> 1) & 3 : first & 3);

        /// <summary>The bytes <see cref="WriteSigned"/> writes for <paramref name="value"/>.</summary>
        public static int SignedLength(int value)
        {
            uint raw = (uint)Math.Abs(value) << 3;
            return 1 + (raw > 0xFFFFFF ? 3 : raw > 0xFFFF ? 2 : raw > 0xFF ? 1 : 0);
        }

        /// <summary>
        /// Writes a signed int with 2-bit length at the start of <paramref name="output"/> (the smallest form: |value|
        /// shifted left 3, bit 0 the sign, bits 1-2 the extra byte count) and returns the bytes written.
        /// </summary>
        public static int WriteSigned(Span<byte> output, int value)
        {
            uint magnitude = (uint)Math.Abs(value);
            uint raw = magnitude << 3;
            int extra = raw > 0xFFFFFF ? 3 : raw > 0xFFFF ? 2 : raw > 0xFF ? 1 : 0;
            raw |= (uint)(extra << 1) | (value < 0 ? 1u : 0u);
            for (int i = 0; i <= extra; i++)
                output[i] = (byte)(raw >> (8 * i));
            return extra + 1;
        }
    }
}
