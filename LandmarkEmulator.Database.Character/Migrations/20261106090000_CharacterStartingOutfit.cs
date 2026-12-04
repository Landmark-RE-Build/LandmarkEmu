using LandmarkEmulator.Database.Character;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LandmarkEmulator.Database.Character.Migrations
{
    /// <summary>
    /// Character-create gear set (Western / Fantasy / Sci-fi): the u32 at the end of CharacterCreateRequest
    /// (CharCreateGearSet.txt ids 1–3). World grants that set's weapon + armour with the starter kit.
    /// </summary>
    [DbContext(typeof(CharacterContext))]
    [Migration("20261106090000_CharacterStartingOutfit")]
    public partial class CharacterStartingOutfit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(name: "startingOutfit", table: "character", type: "int(10) unsigned",
                nullable: false, defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "startingOutfit", table: "character");
        }
    }
}
