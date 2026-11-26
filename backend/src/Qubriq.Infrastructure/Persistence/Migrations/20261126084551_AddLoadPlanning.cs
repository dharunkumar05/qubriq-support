using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qubriq.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoadPlanning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoadPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    VehicleId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    TotalWeightKg = table.Column<double>(type: "double", nullable: false),
                    WeightUtilizationPct = table.Column<double>(type: "double", nullable: false),
                    VolumeUtilizationPct = table.Column<double>(type: "double", nullable: false),
                    CenterOfGravityXCm = table.Column<double>(type: "double", nullable: false),
                    CenterOfGravityYCm = table.Column<double>(type: "double", nullable: false),
                    CenterOfGravityZCm = table.Column<double>(type: "double", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoadPlans", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "LoadPlacements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    LoadPlanId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ShipmentId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    CargoItemId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ItemDescription = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    StopSequence = table.Column<int>(type: "int", nullable: false),
                    XCm = table.Column<double>(type: "double", nullable: false),
                    YCm = table.Column<double>(type: "double", nullable: false),
                    ZCm = table.Column<double>(type: "double", nullable: false),
                    LengthCm = table.Column<double>(type: "double", nullable: false),
                    WidthCm = table.Column<double>(type: "double", nullable: false),
                    HeightCm = table.Column<double>(type: "double", nullable: false),
                    WeightKg = table.Column<double>(type: "double", nullable: false),
                    Orientation = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    IsFragile = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoadPlacements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoadPlacements_LoadPlans_LoadPlanId",
                        column: x => x.LoadPlanId,
                        principalTable: "LoadPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UnplacedLoadItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    LoadPlanId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ShipmentId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    CargoItemId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ItemDescription = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Reason = table.Column<string>(type: "varchar(250)", maxLength: 250, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnplacedLoadItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UnplacedLoadItems_LoadPlans_LoadPlanId",
                        column: x => x.LoadPlanId,
                        principalTable: "LoadPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_LoadPlacements_LoadPlanId",
                table: "LoadPlacements",
                column: "LoadPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_UnplacedLoadItems_LoadPlanId",
                table: "UnplacedLoadItems",
                column: "LoadPlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoadPlacements");

            migrationBuilder.DropTable(
                name: "UnplacedLoadItems");

            migrationBuilder.DropTable(
                name: "LoadPlans");
        }
    }
}
