// Commerce.Requests.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// The InGamePurchase entry points the zone answers itself (world map search, IsTemplateValid) and those of the
// in-process commerce back end (account info, server status, and the subs nothing answers); products, review, account
// store and following have their own parts.

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        /// <summary>
        /// The world map's search bar (Lua Ui.WorldMapClaimTagFilterUpdate → FUN_142cef090 → FUN_1431c31e0):
        /// CommerceSearch {string query, u32 1}. Answered with CommerceSearchResponse (0x3F; 0.589 0x3E, reader FUN_143184530,
        /// handler FUN_1431a8470 → the map's filter FUN_142ceb420 and WorldMap.ClaimFiltersSearchBar NumResults):
        /// {string query, u32 n × {u32, u32}, u32 count, u32 n × u64 site} — the sites on this landscape whose name or
        /// tags hold every word.
        /// </summary>
        public static void Search(Player session, string query)
        {
            // A query that did not read is "" (InGamePurchaseCommerceSearch, lenient).
            query ??= "";
            if (query.Length > 100)
                query = query[..100];
            List<ulong> sites = Claims.Search(session.ZoneId, query);
            session.Send(InGamePurchaseCommerceSearchResponse.Of(query, sites));
            log.Info($"{session.CharacterName} searched the map for \"{query}\": {sites.Count} site(s).");
        }

        /// <summary>
        /// IsTemplateValid (CommerceAreSubTemplatesValidRequest 0x4D): the design must be the player's own; its inner
        /// designs are part of it as saved. Design 0 (a body too short for it) is not valid.
        /// </summary>
        public static void IsTemplateValid(Player player, ulong design)
        {
            bool valid = design != 0 && Templates.FindDesign(player.PlayerGuid, design) != null;
            player.Send(new InGamePurchaseAreSubTemplatesValidResponse { Design = design, Valid = valid });
            log.Info($"{player.CharacterName} asked whether design {design} may be listed: {valid}.");
        }

        /// <summary>AcccountInfoRequest 0x1A → AccountInfoResponse 0x1B.</summary>
        public static void AccountInfo(Player player)
            // ok, "US" (Player Studio sellers had to be US accounts), "USD", a zip code on file: the model's defaults.
            => player.Send(new InGamePurchaseAccountInfoResponse());

        /// <summary>
        /// ServerStatusRequest 0x0D → ServerStatusResponse 0x0E {bool}: 0.695 handler FUN_143256750 reads u16 opcode, u16
        /// sub and one byte, refuses anything after it, and calls Lua OnReceiveServerStatus(bool) [P] (0.589 FUN_1431ab880,
        /// same). True = the store service is up, as the commerce service answers (ProductService; false only from a zone
        /// that cannot reach it) [I: what live's bool meant, L124]. Sent by the Lua native
        /// InGamePurchaseStoreScreen.RequestServerStatus, which no shipped script calls (L124); answered so a page or
        /// script that does gets the same reply in both commerce modes. Until 2026-10-18 unanswered in-process.
        /// </summary>
        public static void ServerStatus(Player player) => player.Send(new InGamePurchaseServerStatusResponse { Up = true });

        /// <summary>
        /// An InGamePurchase request for the in-process commerce back end whose sub has no model (reached through
        /// <see cref="WorldChannel.ICommerceService.InGamePurchaseRequest"/> from InGamePurchaseHandler's fallback), or a
        /// PointOfNeedRequest 0x47 that is not upkeep (passed on by InGamePurchaseSitesHandler): nothing answers it; it is
        /// logged with its body. The subs with a model have their own methods (products, review, account store,
        /// following); upkeep, site screenshots and the wallet are answered before this.
        /// </summary>
        public static void Unanswered(Player session, SubMessage request)
            => log.Info($"Commerce request 0x{request.Sub:X2} from {session.CharacterName}: {BitConverter.ToString(request.Body.ToArray())}");
    }
}
