using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodShareUSA.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDriverMatchingWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DriverAssignment_AssignedAt",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DriverAssignment_DriverId",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PickupLatitude",
                table: "Orders",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PickupLongitude",
                table: "Orders",
                type: "REAL",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DriverAvailability",
                columns: table => new
                {
                    DriverId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Latitude = table.Column<double>(type: "REAL", nullable: false),
                    Longitude = table.Column<double>(type: "REAL", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverAvailability", x => x.DriverId);
                });

            migrationBuilder.CreateTable(
                name: "DriverLocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DriverId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Latitude = table.Column<double>(type: "REAL", nullable: false),
                    Longitude = table.Column<double>(type: "REAL", nullable: false),
                    Timestamp = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverLocations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DriverOffers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    OrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DriverId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OfferedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverOffers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DriverAvailability_UpdatedAt",
                table: "DriverAvailability",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_DriverLocations_DriverId_Timestamp",
                table: "DriverLocations",
                columns: new[] { "DriverId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverLocations_OrderId_Timestamp",
                table: "DriverLocations",
                columns: new[] { "OrderId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverOffers_DriverId_Status_OfferedAt",
                table: "DriverOffers",
                columns: new[] { "DriverId", "Status", "OfferedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverOffers_OrderId_DriverId",
                table: "DriverOffers",
                columns: new[] { "OrderId", "DriverId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DriverAvailability");

            migrationBuilder.DropTable(
                name: "DriverLocations");

            migrationBuilder.DropTable(
                name: "DriverOffers");

            migrationBuilder.DropColumn(
                name: "DriverAssignment_AssignedAt",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DriverAssignment_DriverId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PickupLatitude",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PickupLongitude",
                table: "Orders");
        }
    }
}
