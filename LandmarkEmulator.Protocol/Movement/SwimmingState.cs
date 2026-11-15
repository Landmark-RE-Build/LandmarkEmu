// SwimmingState.cs: the byte work on a HeroicMovement 0x105 SwimmingUpdate state (rewrite step W3.3, docs/refactor-plan.md
// "Packet models": movement bodies move to Protocol/Movement; was HeroicMovement.Quantise / Round in the world server's
// Game/Combat/HeroicMovement.cs, which keeps the steps and the relay rules).
using System.Buffers.Binary;

namespace LandmarkEmulator.Protocol.Movement
{
    /// <summary>
    /// A SwimmingUpdate state as the client sends it (HeroicMovement 0x105 sub 3, the body after the u64 entity; writer
    /// FUN_14358bc70, reader FUN_142c1ffa0) [P]: <c>{u8 flags, f32 depth, [flags &amp; 0x40: f32 surface height, f32
    /// second height]}</c>. The relay keeps it as bytes (any extra bytes travel unchanged); this rounds its floats in a
    /// copy.
    /// </summary>
    public static class SwimmingState
    {
        /// <summary>Flag 0x40: under the surface; the two heights follow the depth.</summary>
        public const byte UnderSurface = 0x40;

        /// <summary>
        /// A copy of <paramref name="state"/> with the depth (offset 1) rounded to <paramref name="depthStep"/> and, under
        /// the surface (flag 0x40, a body of at least 13 bytes), the two heights (offsets 5 and 9) to
        /// <paramref name="heightStep"/>; the flags and any extra bytes unchanged. The state must have its depth (5 bytes).
        /// </summary>
        public static byte[] Quantised(byte[] state, float depthStep, float heightStep)
        {
            byte[] next = (byte[])state.Clone();
            Round(next, 1, depthStep);
            if ((next[0] & UnderSurface) != 0 && next.Length >= 13)
            {
                Round(next, 5, heightStep);
                Round(next, 9, heightStep);
            }
            return next;
        }

        /// <summary>Rounds the f32 at <paramref name="offset"/> to a multiple of <paramref name="step"/>; exact 0 and
        /// non-finite values stay as they are, and a non-zero value never becomes 0.</summary>
        private static void Round(byte[] body, int offset, float step)
        {
            float value = BinaryPrimitives.ReadSingleLittleEndian(body.AsSpan(offset));
            if (value == 0f || !float.IsFinite(value))
                return;
            float rounded = MathF.Round(value / step) * step;
            if (rounded == 0f)
                rounded = MathF.CopySign(step, value);
            BinaryPrimitives.WriteSingleLittleEndian(body.AsSpan(offset), rounded);
        }
    }
}
