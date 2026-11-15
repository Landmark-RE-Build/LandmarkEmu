#nullable disable

namespace LandmarkEmulator.Database.World.Migrations
{
    /// <summary>
    /// The world database's first migration: the nine world tables exactly as the character context's migrations left
    /// them (20261105090000_CharacterNpcFlag), generated from WorldContext. A fresh world database is created by it. A
    /// world database made before the split already has these tables from the character context's migrations: it is
    /// adopted instead (the baseline's history row is written without running Up).
    /// </summary>
    public partial class WorldBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "chest_item",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    chestGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    itemDefinitionId = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    count = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    slot = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    wear = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    depositorGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false, defaultValue: 0ul),
                    autoResupply = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "claim",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    ownerGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false, defaultValue: 0ul),
                    name = table.Column<string>(type: "varchar(64)", nullable: true, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    minX = table.Column<double>(type: "double", nullable: false, defaultValue: 0.0),
                    minY = table.Column<double>(type: "double", nullable: false, defaultValue: 0.0),
                    minZ = table.Column<double>(type: "double", nullable: false, defaultValue: 0.0),
                    maxX = table.Column<double>(type: "double", nullable: false, defaultValue: 0.0),
                    maxY = table.Column<double>(type: "double", nullable: false, defaultValue: 0.0),
                    maxZ = table.Column<double>(type: "double", nullable: false, defaultValue: 0.0),
                    defaultPermissions = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    groupPermissions = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    guildPermissions = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    zoneId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 406u),
                    timeHour = table.Column<int>(type: "int(11)", nullable: false, defaultValue: -1),
                    timeRate = table.Column<float>(type: "float", nullable: false, defaultValue: 1f),
                    visitorTimeHour = table.Column<int>(type: "int(11)", nullable: false, defaultValue: -1),
                    visitorTimeRate = table.Column<float>(type: "float", nullable: false, defaultValue: 1f),
                    description = table.Column<string>(type: "varchar(512)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    tags = table.Column<string>(type: "varchar(512)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    playMode = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    adventureFlags = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false, defaultValue: 0ul),
                    inventory = table.Column<string>(type: "varchar(4096)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "claim_permission",
                columns: table => new
                {
                    claimId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    characterId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    mask = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => new { x.claimId, x.characterId });
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "claim_vendor_item",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    vendorId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    ownerGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    itemDefinitionId = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    count = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    price = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    feePaid = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    listedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "site_template_instance",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    zoneId = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    siteGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    templateGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    placedBy = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    minX = table.Column<double>(type: "double", nullable: false),
                    minY = table.Column<double>(type: "double", nullable: false),
                    minZ = table.Column<double>(type: "double", nullable: false),
                    maxX = table.Column<double>(type: "double", nullable: false),
                    maxY = table.Column<double>(type: "double", nullable: false),
                    maxZ = table.Column<double>(type: "double", nullable: false),
                    placedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "world_area",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    zoneId = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    ownerId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    propId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    data = table.Column<byte[]>(type: "blob", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "world_prop",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    propId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    modelId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    nameId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    ownerGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false, defaultValue: 0ul),
                    positionX = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    positionY = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    positionZ = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    rotationX = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    rotationY = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    rotationZ = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    rotationW = table.Column<float>(type: "float", nullable: false, defaultValue: 1f),
                    scale = table.Column<float>(type: "float", nullable: false, defaultValue: 1f),
                    zoneId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 406u),
                    tintAlias = table.Column<string>(type: "varchar(64)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    customName = table.Column<string>(type: "varchar(128)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    text = table.Column<string>(type: "varchar(1024)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    disabled = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    packGroup = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false, defaultValue: 0ul),
                    packSpawner = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    paidByItem = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    paidByItemGuid = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false, defaultValue: 0ul)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "world_prop_binding",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    sourceId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    eventId = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    targetId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    actionId = table.Column<uint>(type: "int(10) unsigned", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "world_prop_setting",
                columns: table => new
                {
                    propId = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false),
                    key = table.Column<string>(type: "varchar(64)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    value = table.Column<float>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => new { x.propId, x.key });
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "chestGuid",
                table: "chest_item",
                column: "chestGuid");

            migrationBuilder.CreateIndex(
                name: "ownerGuid",
                table: "claim",
                column: "ownerGuid");

            migrationBuilder.CreateIndex(
                name: "vendorId",
                table: "claim_vendor_item",
                column: "vendorId");

            migrationBuilder.CreateIndex(
                name: "site",
                table: "site_template_instance",
                columns: new[] { "zoneId", "siteGuid" });

            migrationBuilder.CreateIndex(
                name: "ownerGuid",
                table: "world_prop",
                column: "ownerGuid");
        }

        /// <summary>
        /// Refused: the baseline cannot be rolled back. A world database adopted from before the split (WorldAdoption cases
        /// A and B) holds these nine tables with the world's rows and records this migration without Up having created
        /// them, so dropping them would delete the world. Restore a backup of the database instead.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
            => throw new NotSupportedException(
                "WorldBaseline cannot be rolled back: an adopted world database holds the world's rows in these tables, which "
                + "Up did not create. Restore a backup of the world database instead.");
    }
}
