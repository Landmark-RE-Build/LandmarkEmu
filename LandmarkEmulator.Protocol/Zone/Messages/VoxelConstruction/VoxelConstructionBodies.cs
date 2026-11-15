// What the VoxelConstructionBase 0xF4 request models share: the cap on listed cells and the walk over a PropData list
// (rewrite Phase 4 lane L7; Game/Construction/Building.cs held both).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The pieces the client's VoxelConstruction requests share. Their models read a body with the server's own
    /// BitConverter walk (the order and the offsets it always used), so a malformed body fails at the same byte with the
    /// same exception, and what the walk had read by then (the cells listed so far) is still there for the answer.
    /// </summary>
    public static class VoxelConstructionBodies
    {
        /// <summary>
        /// The most cells one edit, selection or paste may list (the server's own cap, sanity only). The client's big
        /// brushes touch 140+ cells (2026-10-13); the old limit of 64 refused them without cell replies, which left every
        /// cell pending on the client (tool hung, its drawing of the edit discarded).
        /// </summary>
        public const int MaxCellsPerEdit = 1024;

        /// <summary>
        /// The position after one TemplateCommon::PropData at <paramref name="p"/> (client reader FUN_142f09280 / writer
        /// FUN_1430afea0; <see cref="TemplatePropData"/>'s layout: u64, 12 × u32, u32 n × 16 bytes, u64, u64, u32, u32 n ×
        /// 20 bytes, u32, string, string, 3 × u32).
        /// Nothing is checked or kept, as the server never read the client's props: a count past the body only moves the
        /// position, and the next read fails.
        /// </summary>
        public static int SkipPropData(byte[] b, int p)
        {
            p += 8 + 12 * 4;
            p += 4 + (int)BitConverter.ToUInt32(b, p) * 16;
            p += 8 + 8 + 4;
            p += 4 + (int)BitConverter.ToUInt32(b, p) * 20;
            p += 4;
            p += 4 + (int)BitConverter.ToUInt32(b, p);
            p += 4 + (int)BitConverter.ToUInt32(b, p);
            return p + 12;
        }

        /// <summary>
        /// Whether <c>TerrainStore.Unpack</c>'s header checks could pass on the <paramref name="length"/> bytes at
        /// <paramref name="p"/> (inside the body, 8 bytes or more, the A1 B2 C3 D4 magic, a raw size up to 4 MiB). A walk
        /// goes on past a cell's blob only when they do; otherwise the server's unpack of it is certain to throw, so the
        /// walk ends there and nothing after it is read, as before.
        /// </summary>
        public static bool CouldBePacked(byte[] body, int p, int length)
        {
            if (length < 8 || length > body.Length - p || body[p] != 0xA1 || body[p + 1] != 0xB2 || body[p + 2] != 0xC3 || body[p + 3] != 0xD4)
                return false;
            int size = body[p + 4] << 24 | body[p + 5] << 16 | body[p + 6] << 8 | body[p + 7];
            return size >= 0 && size <= 1 << 22;
        }

        /// <summary>
        /// <paramref name="body"/>[<paramref name="start"/>..<paramref name="end"/>], or null when the walk's positions do
        /// not make a slice (a count so large that the position wrapped round).
        /// </summary>
        public static byte[] Slice(byte[] body, int start, int end)
            => start >= 0 && start <= end && end <= body.Length ? body[start..end] : null;
    }
}
