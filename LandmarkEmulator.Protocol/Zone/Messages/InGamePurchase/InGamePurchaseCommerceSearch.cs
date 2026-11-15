// InGamePurchaseBase 0x45 sub 0x3E (C→S): the world map's search bar (rewrite Phase 4 lane L8; Game/Economy/
// Commerce.Requests.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceSearch, 0x45 sub 0x3E (0.589 0x3D), C→S [P] (Lua Ui.WorldMapClaimTagFilterUpdate → FUN_142cef090 →
    /// FUN_1431c31e0). Layout: <c>{str query, u32 1}</c>; the server reads the query only, the u32 and anything after it
    /// are kept as <see cref="Tail"/>. Lenient, as the server always read it: the query is read inside a try / catch
    /// exactly as the old reader did (the reader throws on a short body or a string length past the end), so the same
    /// exceptions are thrown and caught; a query that does not read sets <see cref="ZoneMessage.Truncated"/>, an empty
    /// <see cref="Query"/>, and the whole body is the <see cref="Tail"/>. Answered by the zone with
    /// <see cref="InGamePurchaseCommerceSearchResponse"/> (the sites of this landscape).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.CommerceSearch, Direction.ToServer)]
    public sealed class InGamePurchaseCommerceSearch : ZoneMessage
    {
        public string Query { get; set; } = "";

        /// <summary>The u32 after the query (1 from the client) and anything after it; the whole body when it did not read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            try
            {
                Query = reader.ReadStr();
            }
            catch (Exception)
            {
                // A failed string read may have taken its length prefix: step back, so the Tail holds the whole body.
                Truncated = true;
                Query = "";
                reader.ReverseBytePosition((int)(start - reader.BytesRemaining));
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: the body as it came, all in the Tail (the mirror of Read on a short body).
            if (!Truncated)
                writer.WriteStr(Query);
            writer.WriteBytes(Tail);
        }
    }
}
