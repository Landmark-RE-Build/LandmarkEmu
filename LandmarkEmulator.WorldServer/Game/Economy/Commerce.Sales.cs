// Commerce.Sales.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// Buying a listed Player Studio design: its Lumen price, the creator's share and its mail, the sale notice, and taking
// the design (the buyer's own copy).

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        /// <summary>
        /// What a buyer pays for a Player Studio design, in Lumens (L148). On live the buyer paid the creator's price in
        /// Daybreak Cash: the creator sets it in the submission window (PlayerStudioWindow "Set Your Price" →
        /// InGamePurchaseStoreScreen.ProductSetPrice, FUN_143263c60 → commerce manager +0x24), ProductCreate carries it as
        /// its first u32 (0.695 FUN_143262c00 copies +0x24 into the packet) and ProductUpdate after the description [P];
        /// Player Studio designs are priced by their creators in DBC (wiki Player Studio, Showcase; patch notes
        /// P1149-P1212) [W]. This
        /// server has no Daybreak Cash, so the price becomes Lumens at the store's rate (<see cref="Store.LumensFor"/>,
        /// LumensPerDaybreakCash: 25 → 35, 100 → 130, 1000 → 1,300), as every other live DBC price
        /// (trace/0695/agent-store-entitlements.md §1). FreeStore on (<see cref="Store.IsFree"/>): free. The member store
        /// discount (Membership.PriceFor) is not applied: the price is the creator's, the discount is for the server's own
        /// store prices [I].
        /// </summary>
        public static uint StudioPrice(uint creatorPrice) => creatorPrice == 0 || Store.IsFree ? 0 : Store.LumensFor(creatorPrice);

        /// <summary>The creator's share of <paramref name="paid"/> Lumens at <paramref name="percent"/> % (rounded down).</summary>
        public static uint CreatorShare(uint paid, uint percent) => (uint)((ulong)paid * Math.Min(percent, 100u) / 100);

        /// <summary>
        /// Mails a creator their share of a sale: a system mail with the Lumens attached, as a vendor's earnings
        /// (Vendors.Buy); the mail window's Take puts them in the bag. Live paid creators quarterly in real money (paid
        /// out at the end of each quarter, Update Notes 18 Jun 2014) [W]; this server pays at
        /// once, in Lumens [I]. In-process sales and the commerce service's CommercePayout both end here.
        /// </summary>
        public static void MailCreatorShare(ulong creator, string design, string buyer, uint paid, uint share)
        {
            if (share == 0 || creator == 0)
                return;
            Social.SocialServices.Service.SendSystemMail(creator, "Player Studio", $"Sold: {design}",
                $"{buyer} bought your design \"{design}\" from Player Studio for {paid:N0} Lumens. Your share: {share:N0} Lumens, attached.",
                share);
            log.Info($"Player Studio: {share} Lumens mailed to creator 0x{creator:X} for \"{design}\" (bought by {buyer} for {paid}).");
        }

        /// <summary>The line the maker sees when they are online at the sale.</summary>
        public static string SaleNotice(string buyer, string design, uint paid, uint share)
            => paid == 0 ? $"{buyer} took your design \"{design}\" from Player Studio."
                : $"{buyer} bought your design \"{design}\" from Player Studio for {paid:N0} Lumens"
                  + (share > 0 ? $"; your share of {share:N0} Lumens is in your mail." : ".");

        /// <summary>
        /// Buys a listed Player Studio design (the Showcase's Player Studio page) for <see cref="StudioPrice"/> Lumens
        /// (nothing with FreeStore on): the buyer gets their own copy of the design, credited to its maker — the Designs
        /// window files it under Collected — once per product. The Lumens are taken on the world thread just before the copy
        /// is saved (given back if the save fails), as <see cref="Store.Take"/> does; the maker is mailed their share
        /// (<see cref="CreatorShare"/>, WorldServer.json PlayerStudioCreatorSharePercent) and told if online.
        /// </summary>
        public static (bool Ok, string Message) TakeDesign(Player session, ulong productId)
        {
            TemplateModel copy;
            string maker, listing;
            ulong source, makerGuid;
            uint cost;
            using (var context = Db.Characters.NewContext())
            {
                PlayerStudioProductModel product = context.PlayerStudioProduct.FirstOrDefault(p => p.Id == productId);
                if (product == null || product.Status != Listed || product.ItemType != ItemDesign)
                    return (false, "That design is not on Player Studio.");
                if (product.OwnerGuid == session.PlayerGuid)
                    return (false, "That is your own design.");
                if (productId > uint.MaxValue || Unlocks.Has(session, Unlocks.StudioDesign, (uint)productId))
                    return (false, "You already have this design.");
                TemplateModel design = context.Template.FirstOrDefault(t => t.Id == product.TemplateId);
                if (design == null)
                    return (false, "That design is no longer available.");
                // A bought design takes no design storage on live (Templates.StudioDesignsFree), so a full storage
                // doesn't stop the purchase then.
                if (!Templates.StudioDesignsFree && !Templates.HasRoom(session, design))
                    return (false, "Your design storage is full.");
                cost = StudioPrice(product.Price);
                listing = string.IsNullOrEmpty(product.Name) ? design.Name ?? "" : product.Name;
                if (cost > 0 && session.Coins < cost)
                    return (false, $"\"{listing}\" costs {cost:N0} Lumens; you have {session.Coins:N0}.");
                source = design.Id;
                makerGuid = product.OwnerGuid;
                maker = context.Character.Where(c => c.Id == product.OwnerGuid).Select(c => c.Name).FirstOrDefault() ?? "";
                copy = new TemplateModel
                {
                    OwnerGuid = session.PlayerGuid, AuthorName = maker, Name = design.Name, Tags = design.Tags,
                    SizeX = design.SizeX, SizeY = design.SizeY, SizeZ = design.SizeZ, Materials = design.Materials,
                    Blocks = design.Blocks, CreatedAt = GameClock.UtcNow
                };
                if (cost > 0 && !session.ChangeCoins(-cost))
                    return (false, $"\"{listing}\" costs {cost:N0} Lumens; you have {session.Coins:N0}.");
                context.Template.Add(copy);
                try
                {
                    context.SaveChanges();
                }
                catch (Exception e)
                {
                    if (cost > 0)
                        session.ChangeCoins(cost);
                    log.Error($"{session.CharacterName}'s copy of Player Studio design {productId} could not be saved ({e.Message}); Lumens returned.");
                    return (false, "The design could not be saved. Nothing was charged; please try again.");
                }
            }
            Unlocks.Add(session, Unlocks.StudioDesign, (uint)productId);
            RecordSpend(session, cost);   // the reviewer rule (MayReview)
            Templates.CopyImages(source, copy.Id);
            Templates.SendAdded(session, copy);
            Templates.SendLearned(session, copy.Id, copy.Name);
            uint share = CreatorShare(cost, WorldConfig.Current?.PlayerStudioCreatorSharePercent ?? 40);
            MailCreatorShare(makerGuid, listing, session.CharacterName, cost, share);
            if (PlayerManager.FindByGuid(makerGuid) is Player owner)
                Chat.System(owner, SaleNotice(session.CharacterName, listing, cost, share));
            log.Info($"{session.CharacterName} took Player Studio design {productId} '{copy.Name}' by {maker} (copy {copy.Id})"
                + (cost > 0 ? $" for {cost} Lumens; creator's share {share}." : " (free)."));
            return (true, cost > 0 ? $"\"{copy.Name}\" is now in your Designs (Collected), for {cost:N0} Lumens."
                : $"\"{copy.Name}\" is now in your Designs (Collected).");
        }
    }
}
