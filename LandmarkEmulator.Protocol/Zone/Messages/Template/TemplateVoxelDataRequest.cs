// TemplateBase 0xF0 sub 4 (C→S): the client asks for a design's voxels (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelDataRequest, 0xF0 sub 4, C→S [P]: selecting a design in the Designs tab asks for its voxels unless they are
    /// cached (0.695 FUN_1431136c0 asks again only while the record's block count +0x158 is 0). Layout: <c>{u64 first,
    /// u64 guid, bool screenshots}</c>; the server answers <see cref="TemplateVoxelDataResponse"/> for one of the
    /// player's designs (Game/Construction/Templates.SendVoxelData).
    /// <para>Lenient, as the server always read it: a body shorter than the two u64 reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server only counts and logs it); the screenshot flag is
    /// optional (a missing byte is false; any byte but 0 asks for them, <see cref="ImagesFlag"/> keeps the byte); bytes
    /// after it are <see cref="Tail"/>, which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.VoxelDataRequest, Direction.ToServer)]
    public sealed class TemplateVoxelDataRequest : ZoneMessage
    {
        /// <summary>The two u64 the server needs.</summary>
        private const uint Size = 16;

        /// <summary>The first u64, sent back in the answer.</summary>
        public ulong First { get; set; }
        public ulong Guid { get; set; }
        /// <summary>The screenshot flag byte as sent, or null when the body ends before it.</summary>
        public byte? ImagesFlag { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The screenshots were asked for.</summary>
        public bool Images => ImagesFlag is byte flag && flag != 0;

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                First = reader.ReadU64();
                Guid = reader.ReadU64();
                ImagesFlag = reader.TryReadU8(out byte flag) ? flag : null;
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (the mirror of Read on a short body, docs/packets/recipe.md).
            if (!Truncated)
            {
                writer.WriteU64(First);
                writer.WriteU64(Guid);
                if (ImagesFlag is byte flag)
                    writer.WriteU8(flag);
            }
            writer.WriteBytes(Tail);
        }
    }
}
