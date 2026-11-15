#nullable disable

namespace LandmarkEmulator.Database.World.Migrations
{
    /// <summary>
    /// The world's definition tables (docs/refactor-plan.md, "Static data"): <c>definition_kind</c> (which shipped
    /// baseline a kind was merged from), <c>definition</c> (each definition's shipped document and the server owner's
    /// merge patch) and <c>definition_history</c> (every change, append-only). They stay empty until the world runs
    /// with <c>Definitions:Source = Database</c>; the definition seeder (LandmarkEmulator.Definitions) fills them then.
    /// </summary>
    [DbContext(typeof(WorldContext))]
    [Migration("20261114090000_DefinitionTables")]
    public partial class DefinitionTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "definition_kind",
                columns: table => new
                {
                    kind = table.Column<string>(type: "varchar(64)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    schemaVersion = table.Column<int>(type: "int(11)", nullable: false),
                    baselineVersion = table.Column<string>(type: "varchar(32)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    baselineHash = table.Column<string>(type: "char(64)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    envelope = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    seededAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    mergedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    editable = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true)
                },
                constraints: table => table.PrimaryKey("PRIMARY", x => x.kind))
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "definition",
                columns: table => new
                {
                    kind = table.Column<string>(type: "varchar(64)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    defKey = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    sortOrder = table.Column<int>(type: "int(11)", nullable: false),
                    baseline = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    baselineHash = table.Column<string>(type: "char(64)", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    patch = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    state = table.Column<string>(type: "varchar(16)", nullable: false, defaultValue: "baseline")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    conflict = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    schemaVersion = table.Column<int>(type: "int(11)", nullable: false),
                    updatedBy = table.Column<string>(type: "varchar(64)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    updatedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table => table.PrimaryKey("PRIMARY", x => new { x.kind, x.defKey }))
                .Annotation("MySql:CharSet", "utf8mb4");
            migrationBuilder.CreateIndex(name: "kindOrder", table: "definition", columns: new[] { "kind", "sortOrder" });

            migrationBuilder.CreateTable(
                name: "definition_history",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", Microsoft.EntityFrameworkCore.Metadata.MySqlValueGenerationStrategy.IdentityColumn),
                    kind = table.Column<string>(type: "varchar(64)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    defKey = table.Column<string>(type: "varchar(191)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    changedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    changedBy = table.Column<string>(type: "varchar(64)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    action = table.Column<string>(type: "varchar(32)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    oldData = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    newData = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table => table.PrimaryKey("PRIMARY", x => x.id))
                .Annotation("MySql:CharSet", "utf8mb4");
            migrationBuilder.CreateIndex(name: "kindKey", table: "definition_history", columns: new[] { "kind", "defKey" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "definition_history");
            migrationBuilder.DropTable(name: "definition");
            migrationBuilder.DropTable(name: "definition_kind");
        }
    }
}
