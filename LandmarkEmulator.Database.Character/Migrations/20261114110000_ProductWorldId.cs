#nullable disable

namespace LandmarkEmulator.Database.Character.Migrations
{
    /// <summary>
    /// Decision D1 of the database split (docs/refactor-plan.md, "Database split"): <c>player_studio_product.worldId</c>,
    /// the world a gallery listing (itemType 3, templateId = that world's claim id) belongs to. Claim ids are per world,
    /// so with two worlds on one character database each saw the other's listings of the same site number. Existing rows
    /// get 0 ("listed before D1"), which every world still shows, as before; a world stamps its id on the listings it
    /// adds (CharacterContext.GalleryWorld), and only claim listings are filtered by it.
    /// </summary>
    [DbContext(typeof(CharacterContext))]
    [Migration("20261114110000_ProductWorldId")]
    public partial class ProductWorldId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "worldId",
                table: "player_studio_product",
                type: "int(10) unsigned",
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "worldId", table: "player_studio_product");
        }
    }
}
