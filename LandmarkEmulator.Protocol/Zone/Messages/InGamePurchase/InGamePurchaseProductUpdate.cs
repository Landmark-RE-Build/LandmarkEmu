// InGamePurchaseBase 0x45 sub 0x34 (C→S): a product's texts, price or contest markers changed (rewrite Phase 4 lane L8;
// Game/Economy/Commerce.Products.cs and the commerce service's ProductService read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceProductUpdate, 0x45 sub 0x34 (0.589 0x33; writer FUN_143181020 = 0.695 FUN_14322ba80, unchanged), C→S
    /// [P]. Layout: <c>{u64 product (+0x18), str name (+0x38), str description (+0x50), u32 price (+0x68), str tags
    /// (+0x70), u8 +0xa2, u8 +0xa0 enter contest, u8 +0xa3, u8 +0xa4, u8 +0xa1 leave contest, u64, u64, str contest id
    /// (+0x88), str (+0x20)}</c>; the server reads up to the leave-contest byte, the rest is kept as <see cref="Tail"/>.
    /// No answer. Three senders (trace/0695/gallery-695.md §4): the commerce tick for retagged products (a published
    /// site's tags or Play Mode changed, or Publish to Gallery for a site already listed: tags "&lt;site tags&gt;
    /// PlayMode" / "&lt;site tags&gt; "); Claims.EnterContest (name "", description = the entry's, tags = the contest's
    /// "contest_..." tag, the contest id in the trailing string, enter byte 1); Claims.RemoveFromContest (all strings
    /// empty, leave byte 1).
    /// <para>Strict for the first five fields (the old reader dropped a body they did not read, with a warning); the five
    /// flag bytes are lenient, as the server always read them: a body that ends before the fifth sets
    /// <see cref="ZoneMessage.Truncated"/>; the flags read keep their values, the others are 0 (a body without them is a
    /// plain update).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.ProductUpdate, Direction.ToServer)]
    public sealed class InGamePurchaseProductUpdate : ZoneMessage
    {
        public ulong Product { get; set; }
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public uint Price { get; set; }
        public string Tags { get; set; } = "";

        /// <summary>The flag byte +0xa2 [?]; the server never read it.</summary>
        public byte Unknown0 { get; set; }

        /// <summary>+0xa0, set by Claims.EnterContest (non-zero = entering).</summary>
        public byte EnterContest { get; set; }

        /// <summary>The flag bytes +0xa3 and +0xa4 [?]; the server never read them.</summary>
        public byte Unknown1 { get; set; }
        public byte Unknown2 { get; set; }

        /// <summary>+0xa1, set by Claims.RemoveFromContest (non-zero = leaving).</summary>
        public byte LeaveContest { get; set; }

        /// <summary>The bytes after the flags (u64, u64, str contest id, str): the server never read them.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the five flag bytes Read got, kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int flagsRead = 5;

        public override void Read(GamePacketReader reader)
        {
            Product = reader.ReadU64();
            Name = reader.ReadStr();
            Description = reader.ReadStr();
            Price = reader.ReadU32();
            Tags = reader.ReadStr();
            // A body that ends early (shorter than the client's writer makes): the old reader caught the short read and
            // went on with what it had read, so a flag read before the end keeps its value and the others stay 0.
            byte[] flags = new byte[5];
            flagsRead = 0;
            while (flagsRead < flags.Length && reader.TryReadU8(out flags[flagsRead]))
                flagsRead++;
            Truncated = flagsRead < flags.Length;
            (Unknown0, EnterContest, Unknown1, Unknown2, LeaveContest) = (flags[0], flags[1], flags[2], flags[3], flags[4]);
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Product);
            writer.WriteStr(Name);
            writer.WriteStr(Description);
            writer.WriteU32(Price);
            writer.WriteStr(Tags);
            // Truncated: only the flag bytes Read got (the mirror of Read on a short body, docs/packets/recipe.md).
            byte[] flags = { Unknown0, EnterContest, Unknown1, Unknown2, LeaveContest };
            for (int i = 0; i < (Truncated ? flagsRead : flags.Length); i++)
                writer.WriteU8(flags[i]);
            writer.WriteBytes(Tail);
        }
    }
}
