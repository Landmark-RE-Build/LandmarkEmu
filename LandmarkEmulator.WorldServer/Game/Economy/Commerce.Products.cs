// Commerce.Products.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// Player Studio products and gallery listings: reading and checking a ProductCreate (shared with the remote commerce
// service), storing a new product, removing one, and ProductUpdate (texts, price, contest markers).

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        /// <summary>
        /// A ProductCreate the zone has read and checked (<see cref="CheckProduct"/>): item type (2 design, 3 build site),
        /// the item (design template id / claim id), price, the texts as sent (trimmed), and the site for a gallery listing.
        /// </summary>
        public sealed record ProductDraft(uint ItemType, ulong ItemId, uint Price, string Name, string Description, string Tags,
            string Headline, ClaimModel Site)
        {
            public bool Gallery => ItemType == ItemClaim;
        }

        /// <summary>
        /// The zone's half of a ProductCreate (<see cref="InGamePurchaseProductCreateBody"/>): readable, an item of the right type, a name,
        /// a design's price 25 … <see cref="MaxPrice"/> (the creator's price, the first u32), the item exists (9) and is the
        /// player's (0xB; a design also their own work, <see cref="Templates.IsSellable"/>), a design's price is at least its
        /// own minimum (8; <see cref="StudioRules.MinimumPrice"/>), a build site has its three gallery tags (0xC). The listing
        /// fee is the callers' (<see cref="ListingFee"/>). Null with the CreateResponse status to send when refused (the refusal is logged as before). Shared by the
        /// in-process <see cref="CreateProduct"/> and the commerce service's client (RemoteCommerceService), which hands on
        /// only what passes here: the templates and claims are the zone's.
        /// </summary>
        public static ProductDraft CheckProduct(Player session, InGamePurchaseProductCreateBody create, out uint refusal)
        {
            refusal = NotValid;
            if (create.Truncated)
            {
                log.Warn($"Unreadable product from {session.CharacterName} ({create.ReadError}): {BitConverter.ToString(create.Source.ToArray())}");
                return null;
            }
            uint price = create.Price;
            bool gallery = create.FreeListing != 0;
            string name = (create.Name ?? "").Trim(), description = (create.Description ?? "").Trim(),
                tags = (create.Tags ?? "").Trim(), headline = (create.Headline ?? "").Trim();
            // The items read (at most 16, InGamePurchaseProductCreateBody.MaxItems): design or claim guid and item type.
            var items = create.Items.Select(i => (Guid: i.ItemId, Type: i.ItemType)).ToList();
            uint itemType = gallery ? ItemClaim : ItemDesign;
            var item = items.FirstOrDefault(i => i.Type == itemType);
            if (item.Guid == 0 || name.Length == 0 || (!gallery && (price < MinPrice || price > MaxPrice)))
                return null;
            ClaimModel site = gallery ? Claims.Get(item.Guid) : null;
            TemplateModel design = null;
            ulong owner;
            if (gallery)
                owner = site?.OwnerGuid ?? 0;
            else
            {
                using var context = Db.Characters.NewContext();
                design = context.Template.FirstOrDefault(t => t.Id == item.Guid);
                owner = design?.OwnerGuid ?? 0;
            }
            if (owner == 0)
            {
                refusal = ItemNotFound;
                return null;
            }
            if (owner != session.PlayerGuid || (design != null && !Templates.IsSellable(design)))
            {
                // A copy taken from Player Studio (or a Player Design item from someone else) is in the player's designs
                // but not their work: the client refuses it itself (ProductAddItem FUN_143263990 needs the own-design flag
                // +0xf4) [P]; the server answers as for a design that isn't theirs (0xB) [I].
                refusal = TemplateNotOwned;
                return null;
            }
            if (design != null && price < StudioRules.MinimumPrice(Templates.MaterialCount(design.Materials)))
            {
                // The design's own minimum (its TemplateValue, 1 % of the voxels): the client raises the price to it
                // (FUN_143263990) and refuses a lower one (FUN_143263c60, FUN_143262c00 → 0xC), so only a modified client
                // gets here; 8 = CommerceCreateProductPriceTooLow, text 563266 "The price of your item is too low.
                // Please set a price above the minimum." [I: the status live used is not seen].
                log.Info($"{session.CharacterName} priced design {item.Guid} at {price}, below its minimum of {StudioRules.MinimumPrice(Templates.MaterialCount(design.Materials))}.");
                refusal = PriceTooLow;
                return null;
            }
            if (gallery && !Gallery.IsTagged(site.Tags))
            {
                // Launch rule (P4590 / P4591, 13 Apr 2016): a site is listed only with its three gallery tags set. The
                // client disables Publish to Gallery until all three drop-downs are chosen (ClaimManagementWindow
                // GALLERY invalidation) and refuses empty tags itself (Claims.Error.TagsAreInvalid), so this only
                // catches a tag string the drop-downs could not have produced.
                log.Info($"{session.CharacterName} tried to publish build site {item.Guid} without its three gallery tags (\"{site.Tags}\").");
                return null;
            }
            refusal = 0;
            return new ProductDraft(itemType, item.Guid, price, name, description, tags, headline, site);
        }

        /// <summary>
        /// A Player Studio product: one of the player's designs (stored, waiting for peer review), or one of their build
        /// sites published to the gallery (free, listed at once).
        /// </summary>
        public static void CreateProduct(Player session, InGamePurchaseProductCreateBody create)
        {
            ProductDraft draft = CheckProduct(session, create, out uint refusal);
            if (draft == null)
            {
                SendCreateResponse(session, refusal, "");
                return;
            }
            bool gallery = draft.Gallery;
            using var context = Db.Characters.NewContext();
            if (context.PlayerStudioProduct.Any(p => p.TemplateId == draft.ItemId && p.ItemType == draft.ItemType
                && (p.Status == Pending || p.Status == Listed)))
            {
                SendCreateResponse(session, Duplicate, "");
                return;
            }
            // A gallery listing's tags are the site's three tag words; the client appends "PlayMode" when the site is in
            // Play Mode (FUN_142d99b70) and the server takes that state live instead (Gallery.CleanTags).
            var product = new PlayerStudioProductModel
            {
                OwnerGuid = session.PlayerGuid, TemplateId = draft.ItemId, ItemType = draft.ItemType, Name = Clip(draft.Name, 128),
                Description = Clip(draft.Description, 1024), Headline = Clip(draft.Headline, 256),
                Tags = Clip(gallery ? Gallery.CleanTags(draft.Tags) : draft.Tags, 512),
                Price = gallery ? 0 : draft.Price, Status = gallery ? Listed : Pending, CreatedAt = GameClock.UtcNow,
                ListedAt = gallery ? GameClock.UtcNow : null
            };
            // The listing fee (designs only: a gallery listing is free, FUN_143262c00 skips the fee for it), taken just
            // before the product is stored and given back if that fails.
            uint fee = gallery ? 0 : ListingFee(draft.Price);
            if (!ChargeListingFee(session, fee))
            {
                SendCreateResponse(session, CouldNotAffordListingFee, "");
                log.Info($"{session.CharacterName} could not pay the {fee}-Lumen listing fee for design {draft.ItemId} ({session.Coins} Lumens).");
                return;
            }
            context.PlayerStudioProduct.Add(product);
            try
            {
                context.SaveChanges();
            }
            catch (Exception e)
            {
                RefundListingFee(session, fee, "the product could not be saved");
                log.Error($"{session.CharacterName}'s Player Studio product could not be saved: {e.Message}");
                SendCreateResponse(session, 0, "");
                return;
            }
            SendCreateResponse(session, Created, "");
            MarketChanged(product);
            log.Info(gallery
                ? $"{session.CharacterName} published build site {draft.ItemId} to the gallery (product {product.Id} '{product.Name}')."
                : $"{session.CharacterName} submitted Player Studio product {product.Id} '{product.Name}' (design {draft.ItemId})"
                  + (fee > 0 ? $" for a listing fee of {fee} Lumens." : "."));
        }

        /// <summary>
        /// ProductRemove 0x32 (0.589 0x31) {u64 product}: the owner takes a product off (or a site off the gallery). No
        /// answer; a body too short for the product is dropped before (InGamePurchaseProductRemove, lenient).
        /// </summary>
        public static void RemoveProduct(Player session, ulong id)
        {
            PlayerStudioProductModel product;
            using (var context = Db.Characters.NewContext())
            {
                // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): any of the owner's products, as the account store lists them.
                product = context.PlayerStudioProduct.IgnoreQueryFilters().FirstOrDefault(p => p.Id == id && p.OwnerGuid == session.PlayerGuid);
                if (product == null || product.Status == Removed)
                    return;
                product.Status = Removed;
                context.SaveChanges();
            }
            MarketChanged(product);
            if (product.ItemType == ItemClaim)
                Contests.Withdraw(session, product.TemplateId);   // an unlisted site cannot stay in a competition (text 576478)
            log.Info(product.ItemType == ItemClaim
                ? $"{session.CharacterName} unpublished build site {product.TemplateId} from the gallery (product {id} '{product.Name}')."
                : $"{session.CharacterName} removed Player Studio product {id} '{product.Name}'.");
        }

        /// <summary>
        /// ProductUpdate 0x34 (0.589: 0x33; writer FUN_143181020 = 0.695 FUN_14322ba80, unchanged): {u64 product (+0x18),
        /// string name (+0x38), string description (+0x50), u32 price (+0x68), string tags (+0x70), u8 +0xa2, u8 +0xa0
        /// <b>enter contest</b>, u8 +0xa3, u8 +0xa4, u8 +0xa1 <b>leave contest</b>, u64, u64, string contest id (+0x88),
        /// string (+0x20)}. No answer. Three senders (trace/0695/gallery-695.md §4):
        /// <list type="bullet">
        /// <item>the commerce tick, for products the client retagged: a published site's tags changed (SetClaimTags
        /// FUN_1435e3630), its Play Mode changed (ClaimInfoUpdate kind 0x13 handler, part_0069.c 14035) or Publish to
        /// Gallery was pressed for a site that already has a listing (FUN_1435e5a20) — tags = "&lt;site tags&gt;
        /// PlayMode" / "&lt;site tags&gt; " (FUN_142d99b70), name / description / price copied from the listing;</item>
        /// <item>Claims.EnterContest (FUN_1435e5e70 → FUN_1432628e0): name "", description = the entry's description,
        /// tags = the contest's "contest_..." tag, contest id in the trailing string, enter byte 1; then
        /// ClaimsPacketSubmitContestEntry;</item>
        /// <item>Claims.RemoveFromContest (FUN_1435e6240 → FUN_143262a40): all strings empty, leave byte 1.</item>
        /// </list>
        /// The server keeps the gallery listing's own tags (the "PlayMode" word is dropped: the live state is used), and
        /// keeps contest markers apart: the enter flag records the contest tag and hands the description to
        /// <see cref="Contests"/>, the leave flag withdraws the site's entries. The values as sent
        /// (<see cref="InGamePurchaseProductUpdate"/>: a body without the flag bytes is a plain update, one that does not
        /// read up to the tags is dropped with a warning before this); the texts are trimmed here.
        /// </summary>
        public static void UpdateProduct(Player session, ulong id, string name, string description, uint price, string tags,
            bool enterContest, bool leaveContest)
        {
            name = (name ?? "").Trim();
            description = (description ?? "").Trim();
            tags = (tags ?? "").Trim();
            PlayerStudioProductModel product;
            using (var context = Db.Characters.NewContext())
            {
                // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): any of the owner's products, as the account store lists them.
                product = context.PlayerStudioProduct.IgnoreQueryFilters().FirstOrDefault(p => p.Id == id && p.OwnerGuid == session.PlayerGuid);
                if (product == null || product.Status == Removed)
                    return;
                if (enterContest || leaveContest)
                {
                    // Contest markers only: the listing's name, description and tags stay as they are.
                    string contestTag = enterContest && tags.StartsWith(Contests.TagPrefix, StringComparison.OrdinalIgnoreCase) ? tags : "";
                    product.Tags = Clip(Gallery.WithContestTags(product.Tags, leaveContest ? null : contestTag), 512);
                }
                else
                {
                    if (name.Length > 0)
                        product.Name = Clip(name, 128);
                    product.Description = Clip(description, 1024);
                    product.Tags = Clip(product.ItemType == ItemClaim
                        ? Gallery.WithContestTags(Gallery.CleanTags(tags), Gallery.ContestTagsOf(product.Tags)) : tags, 512);
                    // A design's price stays within its own minimum (TemplateValue) and the ceiling. Live charged the fee
                    // difference on a price increase (only the difference was due, Bonus Update Notes 31 Jul 2014); the
                    // 0.695 client has no prompt or wallet check for it (its only fee check is
                    // FUN_143262c00, ProductCreate), so none is charged here (OPEN-LEADS L148).
                    if (product.ItemType == ItemDesign && price <= MaxPrice && price >= StudioRules.MinimumPrice(Templates.MaterialCount(
                            context.Template.Where(t => t.Id == product.TemplateId).Select(t => t.Materials).FirstOrDefault())))
                        product.Price = price;
                }
                context.SaveChanges();
            }
            if (product.ItemType == ItemClaim && enterContest)
                Contests.EntryDescription(product.TemplateId, description);
            else if (product.ItemType == ItemClaim && leaveContest)
                Contests.Withdraw(session, product.TemplateId);
            log.Info($"{session.CharacterName} updated {(product.ItemType == ItemClaim ? "gallery listing" : "Player Studio product")} {id} '{product.Name}'"
                + (enterContest ? $" (entering a contest: \"{tags}\")" : leaveContest ? " (leaving its contests)" : "") + ".");
        }

        private static string Clip(string s, int max) => s.Length <= max ? s : s[..max];
    }
}
