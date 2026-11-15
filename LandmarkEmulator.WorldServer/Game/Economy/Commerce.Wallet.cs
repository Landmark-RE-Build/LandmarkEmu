// Commerce.Wallet.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// The client's wallet (WalletInfoResponse: the player's Lumens while the Player Studio listing fee is charged) and the
// listing fee: whether it is charged, live's minimum and percent in Lumens, the fee for a price, CommerceConfiguration,
// and taking or refunding the fee.

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        /// <summary>
        /// WalletInfoRequest 0x0B → WalletInfoResponse 0x0C {u32 result (1 ok), wallet {u8, u32 balance, u32, string,
        /// string, u8}} (client FUN_143185620): the player's Lumens while the listing fee is charged
        /// (<see cref="WalletHoldsLumens"/>), else an empty wallet. The zone answers it in both commerce modes: the
        /// Lumens are this world's.
        /// </summary>
        public static void SendWalletInfo(Player session)
        {
            // WalletInfoResponse (0x0C; 0.589 reader FUN_143185620 / handler FUN_1431adaf0; 0.695 handler FUN_143258ad0
            // with the wallet reader FUN_1432300e0, same layout): u32 result (1 = ok: only then is the wallet stored), then
            // u8 (+0x59), u32 (+0x50), u32 (+0x54), string (+0), string (+0x28), u8 (+0x58). The handler stores the first
            // u32 as the BALANCE (FUN_143a3bb70 → wallet +0x58 = manager +0x22bc10, when ≥ 0), the second u32 at +0x5c
            // (FUN_143a3bb90, when > 0), the first string at +8 (FUN_143a3bb80) and the last u8 as "zip code on file"
            // (FUN_143a3bba0 → manager +0x22bc18: with it a US account may create Player Studio products, FUN_1431b4c10);
            // then Lua GameEvents:OnWalletInfo(ok, balance) and, on success, the balance as the Character.Currencies row
            // ItemID -1 "DBC" (FUN_142fd19b0: the inventory's Daybreak Cash counter, InventoryDocumentClass.as
            // DBCurrencyDisplay) [P]. Submitting a Player Studio product compares this balance with the listing fee
            // (FUN_143262c00: "can't afford listing fee! Balance=%d Fee=%d" → status 0x10) [P], so while the fee is charged
            // the balance is the player's Lumens, the currency the fee is in (SendConfiguration) — which the inventory's
            // Daybreak Cash counter then shows as well.
            session.Send(new InGamePurchaseWalletInfoResponse
            {
                Balance = WalletHoldsLumens ? Math.Min(session.Coins, (uint)int.MaxValue) : 0u
            });
        }

        /// <summary>
        /// Does the client's wallet carry the player's Lumens? Only while the listing fee is charged
        /// (<see cref="ListingFeeCharged"/>): the client checks the fee against the wallet. Otherwise the wallet stays
        /// empty, as before (no Daybreak Cash on this server).
        /// </summary>
        public static bool WalletHoldsLumens => ListingFeeCharged;

        /// <summary>
        /// The player's Lumens changed (Player.SendCurrencies: at world entry and on every change of the coin
        /// stack): the wallet is re-sent unasked while it carries them, so the client's own listing-fee check sees the
        /// current balance. The client asks for the wallet only from its store screens (Lua
        /// InGamePurchaseStoreScreen.RequestWalletInfo FUN_1435ea7e0; the browser's OnHide FUN_143261420), and its
        /// handler takes an unasked reply like any other (no request id) [P]. One ~25-byte packet beside the currency
        /// update.
        /// </summary>
        public static void WalletChanged(Player session)
        {
            if (WalletHoldsLumens)
                SendWalletInfo(session);
        }

        /// <summary>Is the Player Studio listing fee charged? WorldServer.json PlayerStudioListingFee, never with FreeStore.</summary>
        public static bool ListingFeeCharged => (WorldConfig.Current?.PlayerStudioListingFee ?? true) && !Store.IsFree;

        /// <summary>
        /// Live's minimum listing fee, 100 Daybreak Cash (Fairan [DEV], Update Notes 18 Jun 2014,
        /// design/forum/patches/2014-06-18-41434); still 100 DBC in 2016 (Syrah, 20 Oct 2016, in Game Update 14 Oct
        /// 2016, 2016-10-14-58029 — the launch-era value, briefly switched off then while a bug was fixed); the wiki's
        /// one-off fee of one US dollar (Player Studio) is the same 100 at $0.01 a Daybreak Cash [W].
        /// </summary>
        private const uint LiveMinimumFee = 100;
        /// <summary>
        /// Live's fee percent of the price: 10 % of the price the creator set (Update Notes 18 Jun 2014); a player paid
        /// 604 to list a 6,042 SC design (Hotfix Notes 20 Jun 2014) [W]; not seen changed by 2016 [I].
        /// </summary>
        private const uint LivePercent = 10;

        /// <summary>The minimum listing fee in Lumens: live's 100 DBC at the store's rate (<see cref="Store.LumensFor"/>: 130).</summary>
        public static uint MinimumListingFee => ListingFeeCharged ? Store.LumensFor(LiveMinimumFee) : 0;

        /// <summary>
        /// The fee percent as sent, in Lumens per 100 of price: live's 10 % × LumensPerDaybreakCash (13 at 1.3), so the
        /// fee comes out in Lumens while the price stays the creator's (Daybreak Cash) figure. The wire field is a whole
        /// number: another rate is rounded to the nearest whole percent [I].
        /// </summary>
        public static uint ListingFeePercent
        {
            get
            {
                if (!ListingFeeCharged)
                    return 0;
                double rate = WorldConfig.Current?.LumensPerDaybreakCash ?? 1.3;
                if (rate <= 0 || double.IsNaN(rate) || double.IsInfinity(rate))
                    rate = 1.3;
                return (uint)Math.Min(1000, Math.Round(LivePercent * rate));
            }
        }

        /// <summary>
        /// The listing fee in Lumens for a design priced <paramref name="price"/>, exactly as the client computes and shows
        /// it from <see cref="SendConfiguration"/>'s values (<see cref="StudioRules.ListingFee"/>); 0 when not charged.
        /// 25 → 130, 1,000 → 130, 2,000 → 260, 29,600 → 3,848 Lumens at the default rate.
        /// </summary>
        public static uint ListingFee(uint price)
            => ListingFeeCharged ? StudioRules.ListingFee(price, MinimumListingFee, ListingFeePercent) : 0;

        /// <summary>
        /// CommerceConfiguration 0x2E (S→C; 0.695 reader FUN_14322db60, handler FUN_143252250, dispatcher FUN_143258f50
        /// case 0x2e; 0.589 FUN_1431830a0 / FUN_1431a7380, same) [P]: {u32 minimum fee → manager +0x230578, u32 fee percent
        /// → +0x23057c, u32 minimum price → +0x230580}. ProductInit (FUN_1432636a0) copies them into each new product
        /// (+0x2c, +0x30, +0x28); ProductAddItem (FUN_143263990) raises the minimum price to the design's TemplateValue;
        /// the submission window's data source MarketingData.CommerceAccount.CreateProduct (FUN_14370d890) shows MinPrice,
        /// MinListingFee, ListingFeePercent and ListingFee = max(minimum fee, percent × 0.01 × price) ("[ Listing Fee: n ]",
        /// "[ Minimum Price: n ]", PlayerStudioWindowDocumentClass.as); ProductSetPrice (FUN_143263c60) refuses a price
        /// below either minimum; ProductCreate (FUN_143262c00) refuses the submission with 0x10 when the wallet balance
        /// is below the fee [P]. Sent at world entry: the minimum price is always live's 25; the fee is live's in Lumens
        /// (<see cref="MinimumListingFee"/>, <see cref="ListingFeePercent"/>), or 0 / 0 when it is not charged (FreeStore,
        /// PlayerStudioListingFee off). Never sent before 2026-10-17: the client then had 0 in all three.
        /// </summary>
        public static void SendConfiguration(Player session)
            => session.Send(new InGamePurchaseCommerceConfiguration
            {
                MinimumListingFee = MinimumListingFee, ListingFeePercent = ListingFeePercent, MinimumPrice = StudioRules.MinPrice
            });

        /// <summary>
        /// Takes a design's listing fee (<see cref="ListingFee"/>) on the world thread when the server accepts the
        /// submission; false (nothing taken) when the player cannot pay it. Live: "a non-refundable listing fee"
        /// (client text 563260), kept even if peer review turns the item down ("the listing fee is kept, even if the item
        /// doesn't get approved for sale initially", a player quoting the 18 Jun 2014 livestream) [W]; only a submission
        /// the server refuses gets it back (<see cref="RefundListingFee"/>).
        /// </summary>
        public static bool ChargeListingFee(Player session, uint fee)
            => fee == 0 || session.ChangeCoins(-(long)fee);

        /// <summary>Gives back a listing fee taken for a submission the server then refused.</summary>
        public static void RefundListingFee(Player session, uint fee, string why)
        {
            if (fee == 0)
                return;
            session.ChangeCoins(fee);
            log.Info($"{session.CharacterName}'s Player Studio listing fee of {fee} Lumens returned: {why}.");
        }
    }
}
