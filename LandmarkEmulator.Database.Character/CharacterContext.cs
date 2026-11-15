using LandmarkEmulator.Database.Character.Configurations;
using LandmarkEmulator.Database.Configuration;
using System.Threading;
using System.Threading.Tasks;

namespace LandmarkEmulator.Database.Character
{
    public class CharacterContext : DbContext
    {
        public DbSet<CharacterModel> Character { get; set; }
        public DbSet<CharacterCustomisationModel> CharacterCustomisation { get; set; }
        public DbSet<CharacterItemModel> CharacterItem { get; set; }
        public DbSet<CharacterActionSlotModel> CharacterActionSlot { get; set; }
        public DbSet<CharacterRecipeModel> CharacterRecipe { get; set; }
        public DbSet<CharacterUnlockModel> CharacterUnlock { get; set; }
        public DbSet<CharacterPaletteEntryModel> CharacterPaletteEntry { get; set; }
        public DbSet<CharacterFriendModel> CharacterFriend { get; set; }
        public DbSet<CharacterIgnoreModel> CharacterIgnore { get; set; }
        /// <summary>Client preference documents (PreferencePacketClientXml 0x03; Game.Preferences).</summary>
        public DbSet<CharacterPreferenceModel> CharacterPreference { get; set; }
        /// <summary>Saved bag filters (PlayerFilterUpdatePacket 0xDD sub 4; Game.InventoryFilters).</summary>
        public DbSet<CharacterInventoryFilterModel> CharacterInventoryFilter { get; set; }
        public DbSet<PlayerStudioProductModel> PlayerStudioProduct { get; set; }
        public DbSet<PlayerStudioReviewModel> PlayerStudioReview { get; set; }
        public DbSet<ShowcaseFollowModel> ShowcaseFollow { get; set; }
        public DbSet<ShowcaseDigestRunModel> ShowcaseDigestRun { get; set; }
        public DbSet<CharacterObjectiveModel> CharacterObjective { get; set; }
        public DbSet<CharacterNpcFlagModel> CharacterNpcFlag { get; set; }
        public DbSet<GuildModel> Guild { get; set; }
        public DbSet<GuildMemberModel> GuildMember { get; set; }
        public DbSet<MailModel> Mail { get; set; }
        public DbSet<TemplateModel> Template { get; set; }

        private readonly IDatabaseConfig config;
        private readonly DatabaseType type;

        /// <param name="type">
        /// Character: the shared database (characters, items, guilds, mail, designs...). Zone: one world server's own
        /// database, whose tables the character migrations made before the database split (the world server runs the
        /// legacy part of the chain there: WorldDatabase.Migrate); its world data is read and written through
        /// WorldContext (Db.World).
        /// </param>
        public CharacterContext(IDatabaseConfig config, DatabaseType type = DatabaseType.Character)
        {
            this.config = config;
            this.type = type;
        }

        // ---- decision D1: gallery listings per world ---------------------------------------------------------------

        /// <summary>The <c>itemType</c> of a gallery listing (a build site published to the gallery; Commerce.ItemClaim).</summary>
        public const uint GalleryListingItemType = 3;

        /// <summary>
        /// The world this process runs (its ZoneServerId), set once by the world server at start; 0 (the default: every
        /// other process, the tests) turns the gallery listing filter off. Read into <see cref="GalleryWorldId"/> by each
        /// new context.
        /// </summary>
        public static uint GalleryWorld { get; set; }

        /// <summary>
        /// The world whose gallery listings this context sees (<see cref="GalleryWorld"/> when it was made). The model's
        /// query filter on player_studio_product keeps every design and, of the claim listings, the ones of this world and
        /// the ones made before the worldId column (0); with 0 here it keeps every row. With one world that is every row
        /// it had before, so single-world behaviour is unchanged; with several worlds on one character database, each
        /// sees only its own sites' listings (their claim ids are per world).
        /// <para>The filter is for what D1 fixed and nothing else (Phase 5 core step 4): the world's gallery listing pages
        /// (Commerce.Listings), Commerce.IsOnGallery (its cache, Commerce.LoadMarket) and the duplicate-listing check
        /// (Commerce.CreateProduct). Every other world-server query on player_studio_product that can meet another
        /// world's listing reads with <c>IgnoreQueryFilters()</c> and sees every world's rows, as before D1: the account
        /// store, the owner's remove / update, peer review (the offered product, the vote, the staff queue, the staff
        /// decision, the overruled-rejection count) and the realm-wide following digest (ShowcaseFollow.Compose). The
        /// queries that only ever read designs pass the filter anyway. Tests: Database/GalleryWorldFilterTests.cs.</para>
        /// </summary>
        public uint GalleryWorldId { get; init; } = GalleryWorld;

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            StampGalleryWorld();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            StampGalleryWorld();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Gives every gallery listing added in this context without a world <see cref="GalleryWorldId"/> (SaveChanges
        /// calls it). Looks only at the rows already marked Added, without a change scan.
        /// </summary>
        public void StampGalleryWorld()
        {
            if (GalleryWorldId == 0)
                return;
            bool detect = ChangeTracker.AutoDetectChangesEnabled;
            ChangeTracker.AutoDetectChangesEnabled = false;
            try
            {
                foreach (var entry in ChangeTracker.Entries<PlayerStudioProductModel>())
                    if (entry.State == EntityState.Added && entry.Entity.ItemType == GalleryListingItemType && entry.Entity.WorldId == 0)
                        entry.Entity.WorldId = GalleryWorldId;
            }
            finally
            {
                ChangeTracker.AutoDetectChangesEnabled = detect;
            }
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseConfiguration(config, type);
        }

        /// <remarks>
        /// Keep this model, the migrations and Migrations/CharacterContextModelSnapshot.cs in step: a text or blob column a
        /// migration creates <c>nullable: false</c> needs <c>.IsRequired()</c> in its table's configuration class
        /// (<c>Configurations/</c>, one per table, applied below in this order; this project has no nullable reference
        /// types, so a string or byte[] property is otherwise nullable), or the model reports pending changes against the
        /// snapshot. 2026-10-18: 21 such columns (claim, mail, template, world_area, world_prop, player_studio_product,
        /// character_ignore) lacked it; their migrations always created them NOT NULL (the strings with DEFAULT ''), so the database was right
        /// and no migration was needed.
        /// </remarks>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new CharacterConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterCustomisationConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterItemConfiguration());
            modelBuilder.ApplyConfiguration(new MailConfiguration());
            modelBuilder.ApplyConfiguration(new TemplateConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterActionSlotConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterUnlockConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterPaletteEntryConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterRecipeConfiguration());
            modelBuilder.ApplyConfiguration(new GuildConfiguration());
            modelBuilder.ApplyConfiguration(new GuildMemberConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterObjectiveConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterFriendConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterIgnoreConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterPreferenceConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterNpcFlagConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterInventoryFilterConfiguration());
            modelBuilder.ApplyConfiguration(new PlayerStudioReviewConfiguration());
            modelBuilder.ApplyConfiguration(new PlayerStudioProductConfiguration());
            modelBuilder.ApplyConfiguration(new ShowcaseFollowConfiguration());
            modelBuilder.ApplyConfiguration(new ShowcaseDigestRunConfiguration());
            // D1: a world sees its own gallery listings (and every design); see GalleryWorldId.
            modelBuilder.Entity<PlayerStudioProductModel>().HasQueryFilter(p => GalleryWorldId == 0 || p.ItemType != GalleryListingItemType
                || p.WorldId == 0 || p.WorldId == GalleryWorldId);
        }
    }
}
