// InGamePurchaseBase 0x45 sub 0x3F (S→C): the world map's site search result (rewrite Phase 4 lane L8; written by hand
// in Game/Economy/Commerce.Requests.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceSearchResponse, 0x45 sub 0x3F (0.589 0x3E), S→C [P] (0.589 reader FUN_143184530, handler FUN_1431a8470 →
    /// the map's filter FUN_142ceb420 and WorldMap.ClaimFiltersSearchBar NumResults). Layout: <c>{str query, u32 n × {u32,
    /// u32}, u32 count, u32 n × u64 site}</c>. The server sends the query as it searched it, no {u32, u32} pairs, the
    /// number of sites twice (the count and the list's own count) and the sites on this landscape whose name or tags hold
    /// every word. The answer to CommerceSearch 0x3E.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.CommerceSearchResponse, Direction.ToClient)]
    public sealed class InGamePurchaseCommerceSearchResponse : ZoneMessage
    {
        public string Query { get; set; } = "";

        /// <summary>The {u32, u32} pairs after the query [?]; the server always sent none.</summary>
        public List<StoreBundlePair> Pairs { get; set; } = new();

        /// <summary>The result count (the server sends the number of sites).</summary>
        public uint Count { get; set; }

        public List<ulong> Sites { get; set; } = new();

        /// <summary>The answer for these sites: the count is the number of sites, as the server always sent it.</summary>
        public static InGamePurchaseCommerceSearchResponse Of(string query, List<ulong> sites)
            => new() { Query = query ?? "", Count = (uint)sites.Count, Sites = sites };

        public override void Read(GamePacketReader reader)
        {
            Query = reader.ReadStr();
            Pairs = reader.ReadRecords<StoreBundlePair>(StoreBundlePair.MinimumSize);
            Count = reader.ReadU32();
            Sites = reader.ReadList(r => r.ReadU64(), 8);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Query);
            writer.WriteRecords(Pairs);
            writer.WriteU32(Count);
            writer.WriteList(Sites, (w, site) => w.WriteU64(site));
        }
    }
}
