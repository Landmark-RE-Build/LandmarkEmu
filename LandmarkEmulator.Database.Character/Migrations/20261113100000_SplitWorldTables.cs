#nullable disable

namespace LandmarkEmulator.Database.Character.Migrations
{
    /// <summary>
    /// The database split (docs/refactor-plan.md, "Database split"): the nine world tables leave the character context
    /// (they are LandmarkEmulator.Database.World's now, in each world's own database). Written by hand as renames, never
    /// drops: claim becomes legacy_claim and so on. In an install whose worlds already kept their own databases these
    /// are empty copies; in a bare install (no world database before the split) they hold the world's data, which the
    /// world server's adoption copies into its new world database once (WorldAdoption, case C). A later release may drop
    /// only the empty legacy_* tables. This migration never runs on a world database's connection: the world server
    /// stops the character chain there at 20261105090000_CharacterNpcFlag (WorldDatabase.LastLegacyCharacterMigration).
    /// </summary>
    [DbContext(typeof(CharacterContext))]
    [Migration("20261113100000_SplitWorldTables")]
    public partial class SplitWorldTables : Migration
    {
        /// <summary>The world tables, in the order they are renamed.</summary>
        private static readonly string[] WorldTables =
        [
            "chest_item", "claim", "claim_permission", "claim_vendor_item", "site_template_instance", "world_area",
            "world_prop", "world_prop_binding", "world_prop_setting",
        ];

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (string table in WorldTables)
                migrationBuilder.RenameTable(name: table, newName: "legacy_" + table);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (string table in WorldTables)
                migrationBuilder.RenameTable(name: "legacy_" + table, newName: table);
        }
    }
}
