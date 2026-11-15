// GalleryWorldFilterTests.cs: which world-server queries on player_studio_product the D1 world filter applies to
// (CharacterContext.GalleryWorldId; Phase 5 core step 4 narrowed it to what D1 fixed). No database: the queries are
// translated offline, as in QueryTranslationTests, once for two worlds and once on the model without the filter.

namespace LandmarkEmulator.Tests.Database
{
    /// <summary>
    /// Decision D1 gave player_studio_product a query filter, so a world reads only its own claim listings (their claim
    /// ids are that world's). It is for the world's gallery listing pages (<c>Commerce.Listings</c>),
    /// <c>Commerce.IsOnGallery</c> (its cache, <c>Commerce.LoadMarket</c>) and the duplicate-listing check
    /// (<c>Commerce.CreateProduct</c>) only. Every other query that can meet another world's listing reads with
    /// <c>IgnoreQueryFilters()</c>, so with two worlds on one character database it returns what it returned before D1:
    /// the account store, the owner's remove and update, peer review (the offered product, the vote, the staff queue and
    /// decision, the overruled-rejection count) and the realm-wide following digest.
    ///
    /// <para>How: each query is built here exactly as the server writes it (<see cref="Mirror"/>: the server text, checked
    /// by <see cref="Mirrors_StillMatchTheServerSource"/>; a terminal <c>ToList</c> / <c>Any</c> / <c>Count</c> /
    /// <c>FirstOrDefault</c> becomes the query before it, or the same predicate in a <c>Where</c>) and translated to SQL
    /// on a context of world 1 and of world 2, and on <see cref="PreD1Context"/>, the same model without the filter (what
    /// every query read before D1). A query that sees every world translates to the pre-D1 SQL for both worlds; a
    /// per-world query names <c>worldId</c> and differs from it. With a single world the filter keeps every row it had
    /// before, so nothing changes there either way.</para>
    /// </summary>
    public class GalleryWorldFilterTests
    {
        private sealed class OfflineContext : CharacterContext
        {
            public OfflineContext() : base(null)
            {
            }

            protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
                => optionsBuilder.UseMySql("Server=offline.invalid;Database=lmemu_offline;User ID=none",
                    new MySqlServerVersion(new Version(8, 0, 36)));
        }

        /// <summary>The character model as it was before D1: the same, without the player_studio_product query filter.</summary>
        private sealed class PreD1Context : CharacterContext
        {
            public PreD1Context() : base(null)
            {
            }

            protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
                => optionsBuilder.UseMySql("Server=offline.invalid;Database=lmemu_offline;User ID=none",
                    new MySqlServerVersion(new Version(8, 0, 36)));

            protected override void OnModelCreating(ModelBuilder modelBuilder)
            {
                base.OnModelCreating(modelBuilder);
                modelBuilder.Entity<PlayerStudioProductModel>().HasQueryFilter((System.Linq.Expressions.Expression<Func<PlayerStudioProductModel, bool>>)null);
            }
        }

        /// <summary>One server query: where it lives and its exact text (whitespace runs count as one space).</summary>
        private sealed record Mirror(string Name, string File, string Source, int Count = 1);

        private const string AccountStoreFile = "LandmarkEmulator.WorldServer/Game/Economy/Commerce.AccountStore.cs";
        private const string ProductsFile = "LandmarkEmulator.WorldServer/Game/Economy/Commerce.Products.cs";
        private const string ReviewFile = "LandmarkEmulator.WorldServer/Game/Economy/Commerce.Review.cs";
        private const string MarketFile = "LandmarkEmulator.WorldServer/Game/Economy/Commerce.Market.cs";
        private const string FollowFile = "LandmarkEmulator.WorldServer/Game/Social/ShowcaseFollow.cs";

        // Every world's rows, as before D1.
        private static readonly Mirror AccountStore = new("Commerce.SendAccountStore", AccountStoreFile,
            "products = context.PlayerStudioProduct.IgnoreQueryFilters().AsNoTracking().Where(p => p.OwnerGuid == owner && (p.Status == Pending || p.Status == Listed)).OrderBy(p => p.Id).ToList();");
        private static readonly Mirror OwnersProduct = new("Commerce.RemoveProduct / UpdateProduct", ProductsFile,
            "product = context.PlayerStudioProduct.IgnoreQueryFilters().FirstOrDefault(p => p.Id == id && p.OwnerGuid == session.PlayerGuid);", 2);
        private static readonly Mirror Overruled = new("Commerce.OverruledRejections", ReviewFile,
            "join p in context.PlayerStudioProduct.IgnoreQueryFilters() on v.ProductId equals p.Id where v.ReviewerGuid == reviewer && v.Verdict != VerdictApprove && p.Status == Listed && p.Approvals < approvalsNeeded select v.Id).Count();");
        private static readonly Mirror StaffQueue = new("Commerce.StaffQueue", ReviewFile,
            "var waiting = context.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Status == Pending && p.Rejections >= needed) .OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).ToList();");
        private static readonly Mirror OfferedProduct = new("Commerce.SendProductForReview", ReviewFile,
            "IQueryable<PlayerStudioProductModel> open = context.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Status == Pending && p.Rejections < needed && p.OwnerGuid != session.PlayerGuid && !context.PlayerStudioReview.Any(r => r.ProductId == p.Id && r.ReviewerGuid == session.PlayerGuid));");
        private static readonly Mirror Vote = new("Commerce.SubmitReview", ReviewFile,
            "PlayerStudioProductModel product = context.PlayerStudioProduct.IgnoreQueryFilters().FirstOrDefault(p => p.Id == productId); if (mayReview && product != null");
        private static readonly Mirror StaffDecision = new("Commerce.AdminDecide", ReviewFile,
            "product = context.PlayerStudioProduct.IgnoreQueryFilters().FirstOrDefault(p => p.Id == productId); if (product == null || product.Status != Pending)");
        private static readonly Mirror Digest = new("ShowcaseFollow.Compose", FollowFile,
            "raw = context.PlayerStudioProduct.IgnoreQueryFilters().AsNoTracking() .Where(p => p.Status == Commerce.Listed && (p.ListedAt ?? p.CreatedAt) > since && (p.ListedAt ?? p.CreatedAt) <= until) .Select(p => new { p.Id, p.OwnerGuid, p.Name, p.ItemType, p.Tags, Listed = p.ListedAt ?? p.CreatedAt })");

        // Per world: what D1 was for.
        private static readonly Mirror MarketCache = new("Commerce.LoadMarket (IsOnGallery)", MarketFile,
            "live = context.PlayerStudioProduct.Where(p => p.Status == Pending || p.Status == Listed).ToList();");
        private static readonly Mirror Listings = new("Commerce.Listings", MarketFile,
            "foreach (var p in context.PlayerStudioProduct.Where(p => p.Status == Listed && p.ItemType == ItemClaim) .Select(p => new { p.TemplateId, p.CreatedAt, p.Tags }))");
        private static readonly Mirror DuplicateListing = new("Commerce.CreateProduct (duplicate listing)", ProductsFile,
            "if (context.PlayerStudioProduct.Any(p => p.TemplateId == draft.ItemId && p.ItemType == draft.ItemType && (p.Status == Pending || p.Status == Listed)))");

        private static readonly Mirror[] All =
        {
            AccountStore, OwnersProduct, Overruled, StaffQueue, OfferedProduct, Vote, StaffDecision, Digest, MarketCache, Listings,
            DuplicateListing,
        };

        private const byte Pending = Commerce.Pending, Listed = Commerce.Listed;
        private const uint ItemClaim = Commerce.ItemClaim;
        private const uint VerdictApprove = 1;   // Commerce.VerdictApprove (private const uint)

        /// <summary>The filter's parameter in the SQL (EF names it after the context property it reads).</summary>
        private const string FilterParameter = "GalleryWorldId";

        /// <summary>
        /// The SQL of a query built by <paramref name="build"/> on world 1, world 2 and the pre-D1 model; a query that sees
        /// every world gives the pre-D1 SQL for both worlds.
        /// </summary>
        private static void AssertEveryWorld(Mirror mirror, Func<CharacterContext, IQueryable> build, Func<CharacterContext, IQueryable> preD1)
        {
            using var world1 = new OfflineContext { GalleryWorldId = 1 };
            using var world2 = new OfflineContext { GalleryWorldId = 2 };
            using var before = new PreD1Context { GalleryWorldId = 2 };
            string expected = preD1(before).ToQueryString();
            Assert.True(!expected.Contains(FilterParameter, StringComparison.Ordinal), $"{mirror.Name}: the pre-D1 model has no worldId filter:\n{expected}");
            Assert.True(build(world1).ToQueryString() == expected, $"{mirror.Name}: world 1 should read every world's rows (the pre-D1 SQL)");
            Assert.True(build(world2).ToQueryString() == expected, $"{mirror.Name}: world 2 should read every world's rows (the pre-D1 SQL)");
        }

        /// <summary>A per-world query: the filter is in its SQL for both worlds, so it differs from the pre-D1 SQL.</summary>
        private static void AssertPerWorld(Mirror mirror, Func<CharacterContext, IQueryable> build)
        {
            using var world1 = new OfflineContext { GalleryWorldId = 1 };
            using var world2 = new OfflineContext { GalleryWorldId = 2 };
            using var before = new PreD1Context { GalleryWorldId = 2 };
            string expected = build(before).ToQueryString();
            foreach (OfflineContext world in new[] { world1, world2 })
            {
                string sql = build(world).ToQueryString();
                Assert.True(sql.Contains(FilterParameter, StringComparison.Ordinal) && sql != expected,
                    $"{mirror.Name}: world {world.GalleryWorldId} should read only its own claim listings:\n{sql}");
            }
        }

        // ---- every world, as before D1 ---------------------------------------------------------------------------

        [Fact]
        public void TheAccountStore_ReadsEveryWorld()
        {
            ulong owner = 7;
            AssertEveryWorld(AccountStore,
                c => c.PlayerStudioProduct.IgnoreQueryFilters().AsNoTracking().Where(p => p.OwnerGuid == owner && (p.Status == Pending || p.Status == Listed)).OrderBy(p => p.Id),
                c => c.PlayerStudioProduct.AsNoTracking().Where(p => p.OwnerGuid == owner && (p.Status == Pending || p.Status == Listed)).OrderBy(p => p.Id));
        }

        [Fact]
        public void TheOwnersRemoveAndUpdate_ReadEveryWorld()
        {
            ulong id = 5, playerGuid = 7;
            AssertEveryWorld(OwnersProduct,
                c => c.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Id == id && p.OwnerGuid == playerGuid),
                c => c.PlayerStudioProduct.Where(p => p.Id == id && p.OwnerGuid == playerGuid));
        }

        [Fact]
        public void TheOverruledRejectionCount_ReadsEveryWorld()
        {
            ulong reviewer = 7;
            uint approvalsNeeded = 3;
            AssertEveryWorld(Overruled,
                c => from v in c.PlayerStudioReview
                     join p in c.PlayerStudioProduct.IgnoreQueryFilters() on v.ProductId equals p.Id
                     where v.ReviewerGuid == reviewer && v.Verdict != VerdictApprove && p.Status == Listed && p.Approvals < approvalsNeeded
                     select v.Id,
                c => from v in c.PlayerStudioReview
                     join p in c.PlayerStudioProduct on v.ProductId equals p.Id
                     where v.ReviewerGuid == reviewer && v.Verdict != VerdictApprove && p.Status == Listed && p.Approvals < approvalsNeeded
                     select v.Id);
        }

        [Fact]
        public void TheStaffQueue_ReadsEveryWorld()
        {
            uint needed = 3;
            AssertEveryWorld(StaffQueue,
                c => c.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Status == Pending && p.Rejections >= needed).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id),
                c => c.PlayerStudioProduct.Where(p => p.Status == Pending && p.Rejections >= needed).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id));
        }

        [Fact]
        public void TheProductOfferedForReview_ReadsEveryWorld()
        {
            uint needed = 3;
            ulong playerGuid = 7;
            AssertEveryWorld(OfferedProduct,
                c => c.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Status == Pending && p.Rejections < needed && p.OwnerGuid != playerGuid
                    && !c.PlayerStudioReview.Any(r => r.ProductId == p.Id && r.ReviewerGuid == playerGuid)),
                c => c.PlayerStudioProduct.Where(p => p.Status == Pending && p.Rejections < needed && p.OwnerGuid != playerGuid
                    && !c.PlayerStudioReview.Any(r => r.ProductId == p.Id && r.ReviewerGuid == playerGuid)));
        }

        [Fact]
        public void TheVoteAndTheStaffDecision_ReadEveryWorld()
        {
            ulong productId = 5;
            AssertEveryWorld(Vote, c => c.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Id == productId),
                c => c.PlayerStudioProduct.Where(p => p.Id == productId));
            AssertEveryWorld(StaffDecision, c => c.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Id == productId),
                c => c.PlayerStudioProduct.Where(p => p.Id == productId));
        }

        [Fact]
        public void TheFollowingDigest_ReadsEveryWorld()
        {
            DateTime since = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), until = since.AddDays(1);
            AssertEveryWorld(Digest,
                c => c.PlayerStudioProduct.IgnoreQueryFilters().AsNoTracking()
                    .Where(p => p.Status == Commerce.Listed && (p.ListedAt ?? p.CreatedAt) > since && (p.ListedAt ?? p.CreatedAt) <= until)
                    .Select(p => new { p.Id, p.OwnerGuid, p.Name, p.ItemType, p.Tags, Listed = p.ListedAt ?? p.CreatedAt }),
                c => c.PlayerStudioProduct.AsNoTracking()
                    .Where(p => p.Status == Commerce.Listed && (p.ListedAt ?? p.CreatedAt) > since && (p.ListedAt ?? p.CreatedAt) <= until)
                    .Select(p => new { p.Id, p.OwnerGuid, p.Name, p.ItemType, p.Tags, Listed = p.ListedAt ?? p.CreatedAt }));
        }

        // ---- per world: what D1 fixed ----------------------------------------------------------------------------

        [Fact]
        public void TheGalleryCacheTheListingPagesAndTheDuplicateCheck_StayPerWorld()
        {
            ulong itemId = 5;
            uint itemType = ItemClaim;
            AssertPerWorld(MarketCache, c => c.PlayerStudioProduct.Where(p => p.Status == Pending || p.Status == Listed));
            AssertPerWorld(Listings, c => c.PlayerStudioProduct.Where(p => p.Status == Listed && p.ItemType == ItemClaim)
                .Select(p => new { p.TemplateId, p.CreatedAt, p.Tags }));
            AssertPerWorld(DuplicateListing, c => c.PlayerStudioProduct.Where(p => p.TemplateId == itemId && p.ItemType == itemType
                && (p.Status == Pending || p.Status == Listed)));
        }

        /// <summary>
        /// Every mirrored query text still appears in its server file as often as it says (whitespace runs compared as
        /// one space). If this fails, the server query changed: update the case's source text and its test together.
        /// </summary>
        [Fact]
        public void Mirrors_StillMatchTheServerSource()
        {
            var missing = new List<string>();
            foreach (Mirror m in All)
            {
                string source = Squash(Repo.Read(m.File.Split('/')));
                string text = Squash(m.Source);
                int count = 0;
                for (int at = source.IndexOf(text, StringComparison.Ordinal); at >= 0; at = source.IndexOf(text, at + 1, StringComparison.Ordinal))
                    count++;
                if (count != m.Count)
                    missing.Add($"{m.Name}: {m.File} contains {count} times (not {m.Count}): {m.Source}");
            }
            Assert.True(missing.Count == 0, "the server queries changed; update the mirrors:\n" + string.Join("\n", missing));
        }

        private static string Squash(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ");
    }
}
