// Commerce.Market.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// Which designs are on the marketplace and which build sites on the gallery (a cache loaded once and kept up to date),
// the gallery listings, and the listed Player Studio designs for the Showcase.

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        private static HashSet<ulong> marketDesigns, galleryClaims;

        /// <summary>Loads which designs are on the marketplace and which sites are on the gallery (once).</summary>
        private static void LoadMarket()
        {
            if (marketDesigns != null)
                return;
            List<PlayerStudioProductModel> live;
            using (var context = Db.Characters.NewContext())
                live = context.PlayerStudioProduct.Where(p => p.Status == Pending || p.Status == Listed).ToList();
            galleryClaims = live.Where(p => p.ItemType == ItemClaim && p.Status == Listed).Select(p => p.TemplateId).ToHashSet();
            marketDesigns = live.Where(p => p.ItemType == ItemDesign).Select(p => p.TemplateId).ToHashSet();
        }

        /// <summary>
        /// A design with a product waiting for review or listed: TemplateBasicData IsOnMarketplace, which files it under
        /// the Designs window's Player Studio category.
        /// </summary>
        public static bool IsOnMarketplace(ulong design)
        {
            lock (marketSync)
            {
                LoadMarket();
                return marketDesigns.Contains(design);
            }
        }

        /// <summary>
        /// A build site published to the gallery: the Showcase gallery lists only these (with their tags), only these
        /// can be liked (P5630) or entered into a competition (text 576478), and only these can be visited from the
        /// gallery.
        /// </summary>
        public static bool IsOnGallery(ulong claimId)
        {
            lock (marketSync)
            {
                LoadMarket();
                return galleryClaims.Contains(claimId);
            }
        }

        /// <summary>A build site's gallery listing.</summary>
        public record Listing(ulong Claim, DateTime ListedAt, string ContestTags);

        /// <summary>
        /// Every build site published to the gallery, with when it was listed (the listing's creation; a site taken off
        /// and published again gets a new listing, so "rising stars" = the newest listings, P4670) and the contest tags
        /// its listing carries.
        /// </summary>
        public static Dictionary<ulong, Listing> Listings()
        {
            using var context = Db.Characters.NewContext();
            var result = new Dictionary<ulong, Listing>();
            foreach (var p in context.PlayerStudioProduct.Where(p => p.Status == Listed && p.ItemType == ItemClaim)
                .Select(p => new { p.TemplateId, p.CreatedAt, p.Tags }))
                result[p.TemplateId] = new Listing(p.TemplateId, DateTime.SpecifyKind(p.CreatedAt, DateTimeKind.Utc), Gallery.ContestTagsOf(p.Tags));
            return result;
        }

        /// <summary>A product was created, decided or removed: the caches, and the owner's design record (its category).</summary>
        private static void MarketChanged(PlayerStudioProductModel product)
        {
            bool live = product.Status == Pending || product.Status == Listed;
            lock (marketSync)
            {
                LoadMarket();
                if (product.ItemType == ItemClaim)
                {
                    if (live && product.Status == Listed) galleryClaims.Add(product.TemplateId);
                    else galleryClaims.Remove(product.TemplateId);
                }
                else if (live)
                    marketDesigns.Add(product.TemplateId);
                else
                    marketDesigns.Remove(product.TemplateId);
            }
            if (product.ItemType == ItemDesign && PlayerManager.FindByGuid(product.OwnerGuid) is Player owner)
                Templates.SendUpdated(owner, product.TemplateId);
        }

        /// <summary>
        /// A listed Player Studio design for the Showcase's Player Studio page; <paramref name="Price"/> is the creator's
        /// price as they set it (Daybreak Cash on live; <see cref="StudioPrice"/> gives the Lumens a buyer pays).
        /// </summary>
        public record StudioDesign(ulong Product, string Name, string Description, string Tags, string Author, uint Voxels,
            ulong Template, uint Price);

        /// <summary>The designs peer review accepted (status Listed), newest first, with their makers' names.</summary>
        public static List<StudioDesign> ListedDesigns()
        {
            using var context = Db.Characters.NewContext();
            var products = context.PlayerStudioProduct.Where(p => p.Status == Listed && p.ItemType == ItemDesign)
                .OrderByDescending(p => p.CreatedAt).ToList();
            var names = Db.Characters.GetCharacterNames(products.Select(p => p.OwnerGuid).Distinct());
            var designs = context.Template.Where(t => products.Select(p => p.TemplateId).Contains(t.Id))
                .Select(t => new { t.Id, t.Materials }).ToDictionary(t => t.Id, t => t.Materials);
            return products.Where(p => designs.ContainsKey(p.TemplateId)).Select(p => new StudioDesign(p.Id, p.Name ?? "",
                p.Description ?? "", p.Tags ?? "", names.GetValueOrDefault(p.OwnerGuid, "?"),
                (uint)Templates.MaterialCount(designs[p.TemplateId]), p.TemplateId, p.Price)).ToList();
        }
    }
}
