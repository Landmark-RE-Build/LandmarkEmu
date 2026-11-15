#nullable disable

namespace LandmarkEmulator.Database.World.Migrations
{
    /// <summary>
    /// The comments on this world's build sites' gallery entries (gallery_comment), moved from the character database
    /// (database split step DB9; docs/refactor-plan.md, "Database split"): the same table as the character migration
    /// 20261027090000_GalleryComment made, column for column. A pre-split world database still holds that migration's
    /// empty copy; its adoption renames it to legacy_gallery_comment first (WorldAdoption, case A), so this migration
    /// always creates the table.
    /// </summary>
    [DbContext(typeof(WorldContext))]
    [Migration("20261114100000_GalleryComment")]
    public partial class GalleryComment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "gallery_comment",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", Microsoft.EntityFrameworkCore.Metadata.MySqlValueGenerationStrategy.IdentityColumn),
                    claimId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    authorGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    authorName = table.Column<string>(type: "varchar(64)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    text = table.Column<string>(type: "varchar(512)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    createdAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table => table.PrimaryKey("PRIMARY", x => x.id))
                .Annotation("MySql:CharSet", "utf8mb4");
            migrationBuilder.CreateIndex(name: "claimId", table: "gallery_comment", column: "claimId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "gallery_comment");
        }
    }
}
