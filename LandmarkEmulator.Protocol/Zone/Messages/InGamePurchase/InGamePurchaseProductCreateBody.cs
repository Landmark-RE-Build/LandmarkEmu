// InGamePurchaseBase 0x45 subs 0x2F / 0x30 (C→S): the body a Player Studio submission or a gallery listing starts with
// (rewrite Phase 4 lane L8; Game/Economy/Commerce.Products.cs read it by hand in CheckProduct).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The ProductCreate body of <see cref="InGamePurchaseProductCreate"/> (0x2F) and
    /// <see cref="InGamePurchaseTemplateProductCreate"/> (0.695's 0x30, whose body starts with the same one) [P] (client
    /// FUN_1431b7c20, sent by FUN_14318a170; captured). Layout: <c>{u32 price, u32, u32, str name, str description, str
    /// tags, u32 n × <see cref="CommerceProductItem"/> (writer FUN_143181750), u8 free listing (a build site to the
    /// gallery, FUN_1431b8df0), str headline}</c>, then a u32 the server never read (and 0x30's own fields), kept as
    /// <see cref="Tail"/>. The price is the creator's; item type 2 is a design, 3 a build site.
    /// <para>The server reads at most 16 items whatever the count says (<see cref="Count"/> is the count as sent): with a
    /// count above 16 the free-listing byte and the headline come from the 17th item's bytes, as the old reader did.</para>
    /// <para>Lenient, as the server always read it: the reads run inside a try / catch exactly as the old reader did (the
    /// reader throws on a short body or a string length past the end), so the same exceptions are thrown and caught. A
    /// body they fail on sets <see cref="ZoneMessage.Truncated"/> and <see cref="ReadError"/>, and the whole body is the
    /// <see cref="Tail"/>; the server then answers "not valid" (CommerceProductCreateResponse 0xC). The answer is
    /// <see cref="InGamePurchaseProductCreateResponse"/>.</para>
    /// </summary>
    public abstract class InGamePurchaseProductCreateBody : ZoneMessage
    {
        /// <summary>The most items the server reads.</summary>
        public const int MaxItems = 16;

        /// <summary>The creator's price (a design's; 0 for a gallery listing).</summary>
        public uint Price { get; set; }

        /// <summary>The two u32 after the price [?]; the server never read them.</summary>
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }

        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string Tags { get; set; } = "";

        /// <summary>The items read (at most <see cref="MaxItems"/>).</summary>
        public List<CommerceProductItem> Items { get; set; } = new();

        /// <summary>The free-listing byte: set for a build site published to the gallery.</summary>
        public byte FreeListing { get; set; }

        public string Headline { get; set; } = "";

        /// <summary>The bytes after the headline (a u32, and 0x30's own fields); the whole body when Read failed.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>Why Read failed (the reader's exception message), for the server's log line. Not part of the wire.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public string ReadError { get; private set; }

        /// <summary>The item count as sent, kept for <see cref="Write"/> (null for a model built in code: the items' count).</summary>
        private uint? count;

        /// <summary>The item count as sent (the items' count for a model built in code).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public uint Count => count ?? (uint)Items.Count;

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            try
            {
                Price = reader.ReadU32();
                Unknown0 = reader.ReadU32();
                Unknown1 = reader.ReadU32();
                Name = reader.ReadStr();
                Description = reader.ReadStr();
                Tags = reader.ReadStr();
                count = reader.ReadU32();
                Items = new List<CommerceProductItem>();
                for (uint i = 0; i < count && i < MaxItems; i++)
                    Items.Add(reader.ReadRecord<CommerceProductItem>());
                FreeListing = reader.ReadU8();
                Headline = reader.ReadStr();
            }
            catch (Exception e)
            {
                Truncated = true;
                ReadError = e.Message;
                // Nothing of a body that does not read is a field: step back to its start, so the Tail holds all of it.
                reader.ReverseBytePosition((int)(start - reader.BytesRemaining));
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: the body as it came, all in the Tail (the mirror of Read on a short body, docs/packets/recipe.md).
            if (!Truncated)
            {
                writer.WriteU32(Price);
                writer.WriteU32(Unknown0);
                writer.WriteU32(Unknown1);
                writer.WriteStr(Name);
                writer.WriteStr(Description);
                writer.WriteStr(Tags);
                writer.WriteU32(Count);
                foreach (CommerceProductItem item in Items)
                    writer.WriteRecord(item);
                writer.WriteU8(FreeListing);
                writer.WriteStr(Headline);
            }
            writer.WriteBytes(Tail);
        }
    }
}
