#nullable disable

namespace LandmarkEmulator.Database.Character.Migrations
{
    /// <summary>
    /// The database split's step DB9 (docs/refactor-plan.md, "Database split"): gallery_comment leaves the character
    /// context. Its rows are keyed by a claim id, which is one world's, so the comments belong to each world's own
    /// database (LandmarkEmulator.Database.World, world migration GalleryComment). Written by hand as a rename, never a
    /// drop: gallery_comment becomes legacy_gallery_comment, and the world that imports a pre-split install's world rows
    /// (world 1) copies them into its own gallery_comment once (WorldAdoption.MovedImports). A later release may drop
    /// the table once it is empty everywhere. Like SplitWorldTables, it never runs on a world database's connection.
    /// </summary>
    [DbContext(typeof(CharacterContext))]
    [Migration("20261114100000_GalleryCommentToWorld")]
    public partial class GalleryCommentToWorld : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(name: "gallery_comment", newName: "legacy_gallery_comment");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(name: "legacy_gallery_comment", newName: "gallery_comment");
        }
    }
}
