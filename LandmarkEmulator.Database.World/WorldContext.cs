// The EF Core context of one world's own database (lmemu_world_<id>): docs/refactor-plan.md, "Database split".
using LandmarkEmulator.Database.Configuration;
using LandmarkEmulator.Database.World.Configurations;

namespace LandmarkEmulator.Database.World
{
    /// <summary>
    /// The world tables of one world server: build sites (claim, claim_permission, claim_vendor_item), placed props and
    /// their links and settings (world_prop, world_prop_binding, world_prop_setting), Area Tool volumes (world_area), chest
    /// contents (chest_item) and placed designs (site_template_instance); and the world's definitions (definition_kind,
    /// definition, definition_history: the shipped definitions with the server owner's edits) and the comments on its
    /// build sites' gallery entries (gallery_comment). Table and column names are the ones these tables
    /// always had in CharacterContext (the definition tables are this context's own), so a pre-split world database is adopted as it is. It has no character table:
    /// world data is reached only through this context.
    /// </summary>
    public class WorldContext : DbContext
    {
        public DbSet<WorldPropModel> WorldProp { get; set; }
        public DbSet<ChestItemModel> ChestItem { get; set; }
        public DbSet<ClaimModel> Claim { get; set; }
        public DbSet<ClaimPermissionModel> ClaimPermission { get; set; }
        public DbSet<WorldPropBindingModel> WorldPropBinding { get; set; }
        public DbSet<WorldPropSettingModel> WorldPropSetting { get; set; }
        /// <summary>Trigger volumes made with the Area Tool (Linking Area boxes): Game.AreaDefinitions.</summary>
        public DbSet<WorldAreaModel> WorldArea { get; set; }
        public DbSet<ClaimVendorItemModel> ClaimVendorItem { get; set; }
        public DbSet<SiteTemplateInstanceModel> SiteTemplateInstance { get; set; }
        /// <summary>The world's definition kinds: which shipped baseline each was merged from (DefinitionSeeder).</summary>
        public DbSet<DefinitionKindModel> DefinitionKind { get; set; }
        /// <summary>The world's definitions: the shipped documents and the server owner's patches.</summary>
        public DbSet<DefinitionModel> Definition { get; set; }
        /// <summary>Every change of the world's definitions (append-only).</summary>
        public DbSet<DefinitionHistoryModel> DefinitionHistory { get; set; }
        /// <summary>Comments on this world's build sites' gallery entries (Game.Gallery; moved from CharacterContext).</summary>
        public DbSet<GalleryCommentModel> GalleryComment { get; set; }

        private readonly IDatabaseConfig config;
        private readonly DatabaseType type;

        /// <param name="type">The connection string the world data is on (see <see cref="WorldDatabase"/>).</param>
        public WorldContext(IDatabaseConfig config, DatabaseType type)
        {
            this.config = config;
            this.type = type;
        }

        /// <summary>For the design-time factory (migrations), which supplies its own options.</summary>
        public WorldContext(DbContextOptions<WorldContext> options) : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseConfiguration(config, type);
        }

        /// <remarks>
        /// One configuration class per table (<c>Configurations/</c>), applied in the order CharacterContext applied them
        /// while it still held these tables. Keep this model, the migrations and
        /// Migrations/WorldContextModelSnapshot.cs in step (a NOT NULL text or blob column needs <c>.IsRequired()</c>).
        /// </remarks>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new ChestItemConfiguration());
            modelBuilder.ApplyConfiguration(new WorldPropConfiguration());
            modelBuilder.ApplyConfiguration(new ClaimConfiguration());
            modelBuilder.ApplyConfiguration(new ClaimVendorItemConfiguration());
            modelBuilder.ApplyConfiguration(new WorldAreaConfiguration());
            modelBuilder.ApplyConfiguration(new WorldPropSettingConfiguration());
            modelBuilder.ApplyConfiguration(new WorldPropBindingConfiguration());
            modelBuilder.ApplyConfiguration(new SiteTemplateInstanceConfiguration());
            modelBuilder.ApplyConfiguration(new ClaimPermissionConfiguration());
            // Added after the split (migration DefinitionTables).
            modelBuilder.ApplyConfiguration(new DefinitionKindConfiguration());
            modelBuilder.ApplyConfiguration(new DefinitionConfiguration());
            modelBuilder.ApplyConfiguration(new DefinitionHistoryConfiguration());
            // Moved from CharacterContext (migration GalleryComment; the character one renames its table legacy_gallery_comment).
            modelBuilder.ApplyConfiguration(new GalleryCommentConfiguration());
        }
    }
}
