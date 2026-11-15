// A Player Studio / Marketplace product as the InGamePurchase 0x45 messages carry it (rewrite Phase 4 lane L8; written
// by hand in Game/Economy/Commerce.Network.cs and the commerce service's ClientPackets before). Used by this family only,
// so it lives next to its messages.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A Product (reader FUN_143184930; column names from the client's data sources FUN_143652d10 and FUN_143647020) [P]:
    /// <c>{u64 product id, u64, u32 bundle id, u32 quantity, u32 price, u32, u32 rating (likes), str name, str
    /// description, u64 created (Unix s), u64 last purchased, u32 status, str search tags, u32 n × ProductItem}</c>.
    /// BundleId must not be 0 (the client only sends ProductRemove for a product with one), so this server sends the
    /// product id; Status is this server's (0 waiting, 1 listed: the client only tests for -1). The two unnamed fields
    /// are read nowhere in 0.589 and are sent as 0. Carried by <see cref="InGamePurchaseAccountStore"/> and
    /// <see cref="InGamePurchaseReviewProductResponse"/>; <see cref="Of"/> is the one mapping the world and the commerce
    /// service use.
    /// </summary>
    public sealed class CommerceProduct : IZoneRecord
    {
        /// <summary>The smallest product on the wire (empty strings, no items).</summary>
        public const uint MinimumSize = 8 + 8 + 5 * 4 + 4 + 4 + 8 + 8 + 4 + 4 + 4;

        public ulong ProductId { get; set; }

        /// <summary>The u64 after the product id [?]; the server always sent 0.</summary>
        public ulong Unknown0 { get; set; }

        public uint BundleId { get; set; }
        public uint Quantity { get; set; }
        public uint Price { get; set; }

        /// <summary>The u32 after the price [?]; the server always sent 0.</summary>
        public uint Unknown1 { get; set; }

        /// <summary>Rating: the product's approvals on this server (the client shows it as likes).</summary>
        public uint Rating { get; set; }

        public string Name { get; set; } = "";
        public string Description { get; set; } = "";

        /// <summary>When the product was made, Unix seconds.</summary>
        public ulong Created { get; set; }

        /// <summary>When it was last bought, Unix seconds; the server always sent 0.</summary>
        public ulong LastPurchased { get; set; }

        public uint Status { get; set; }
        public string SearchTags { get; set; } = "";
        public List<CommerceProductItem> Items { get; set; } = new();

        /// <summary>
        /// The product as both processes wrote it (the world's Commerce.Product and the commerce service's
        /// ClientPackets.Product, hand-written WriteProduct methods before): bundle id = the product id, quantity 1, one
        /// item (quantity 1) whose string is <paramref name="itemData"/> (a design's TemplateData XML, "" for a build
        /// site). <paramref name="createdAt"/> is taken as UTC.
        /// </summary>
        public static CommerceProduct Of(ulong id, uint price, uint approvals, string name, string description, DateTime createdAt,
            uint status, string tags, ulong item, uint itemType, string itemData)
            => new()
            {
                ProductId = id, BundleId = (uint)id, Quantity = 1, Price = price, Rating = approvals, Name = name ?? "",
                Description = description ?? "",
                Created = (ulong)new DateTimeOffset(DateTime.SpecifyKind(createdAt, DateTimeKind.Utc)).ToUnixTimeSeconds(),
                Status = status, SearchTags = tags ?? "",
                Items = new List<CommerceProductItem> { new() { ItemId = item, ItemType = itemType, Quantity = 1, Data = itemData ?? "" } }
            };

        /// <summary>The empty product (id 0, no items): "nothing to review", which leaves the client's popup off.</summary>
        public static CommerceProduct Empty() => new();

        public void Read(GamePacketReader reader)
        {
            ProductId = reader.ReadU64();
            Unknown0 = reader.ReadU64();
            BundleId = reader.ReadU32();
            Quantity = reader.ReadU32();
            Price = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Rating = reader.ReadU32();
            Name = reader.ReadStr();
            Description = reader.ReadStr();
            Created = reader.ReadU64();
            LastPurchased = reader.ReadU64();
            Status = reader.ReadU32();
            SearchTags = reader.ReadStr();
            Items = reader.ReadRecords<CommerceProductItem>(CommerceProductItem.MinimumSize);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(ProductId);
            writer.WriteU64(Unknown0);
            writer.WriteU32(BundleId);
            writer.WriteU32(Quantity);
            writer.WriteU32(Price);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Rating);
            writer.WriteStr(Name);
            writer.WriteStr(Description);
            writer.WriteU64(Created);
            writer.WriteU64(LastPurchased);
            writer.WriteU32(Status);
            writer.WriteStr(SearchTags);
            writer.WriteRecords(Items);
        }
    }
}
