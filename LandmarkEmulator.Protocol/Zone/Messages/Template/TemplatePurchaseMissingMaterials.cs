// TemplateBase 0xF0 sub 0x1F (C→S): the offered material bundles bought (rewrite Phase 4 lane L7; the layout
// Game/Construction/DesignMaterials.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PurchaseMissing, 0xF0 sub 0x1F, C→S [P] (Lua Templates.PurchaseMissingTemplateMaterials, builder 0.695
    /// FUN_1431118e0). Layout: <c>{u64 design, u32 n × {u32 recipe, u32 crafts}, u32 total}</c>. No answer packet exists:
    /// the items and Lumens update (Game/Construction/DesignMaterials.Purchase).
    /// <para>Lenient, as the server always read it: a body shorter than the design and the count reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server only counts and logs it). The rows are read while
    /// whole ones are left, at most <see cref="Count"/> (<see cref="RowsTruncated"/> when the body ends first, which the
    /// server treats as unreadable); the rest, the total included (the server prices from its tables and never read it),
    /// is <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.PurchaseMissingMaterials, Direction.ToServer)]
    public sealed class TemplatePurchaseMissingMaterials : ZoneMessage
    {
        public ulong Design { get; set; }
        /// <summary>The row count as sent.</summary>
        public uint Count { get; set; }
        public List<(uint Recipe, uint Crafts)> Rows { get; set; } = new();
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The body ended before <see cref="Count"/> whole rows.</summary>
        public bool RowsTruncated => Rows.Count < Count;

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 12)
                Truncated = true;
            else
            {
                Design = reader.ReadU64();
                Count = reader.ReadU32();
                Rows = new List<(uint, uint)>();
                while (Rows.Count < Count && reader.BytesRemaining >= 8)
                    Rows.Add((reader.ReadU32(), reader.ReadU32()));
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (the mirror of Read on a short body, docs/packets/recipe.md);
            // otherwise the count as sent and the rows Read got.
            if (!Truncated)
            {
                writer.WriteU64(Design);
                writer.WriteU32(Count);
                foreach ((uint recipe, uint crafts) in Rows)
                {
                    writer.WriteU32(recipe);
                    writer.WriteU32(crafts);
                }
            }
            writer.WriteBytes(Tail);
        }
    }
}
