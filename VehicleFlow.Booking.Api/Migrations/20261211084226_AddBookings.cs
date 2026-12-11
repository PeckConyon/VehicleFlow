using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleFlow.Booking.Api.Migrations;

/// <inheritdoc />
public partial class _20261211084226_AddBookings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Customers_TenantId",
            table: "Customers");

        migrationBuilder.AddUniqueConstraint(
            name: "AK_Customers_TenantId_Id",
            table: "Customers",
            columns: new[] { "TenantId", "Id" });

        migrationBuilder.CreateTable(
            name: "Bookings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PickupDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                DropOffDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                PlannedStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                PlannedEndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                AgreedFare = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                DriverId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                VehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bookings", x => x.Id);
                table.CheckConstraint("CK_Bookings_PlannedInterval", "[PlannedEndUtc] > [PlannedStartUtc]");
                table.CheckConstraint("CK_Bookings_PositiveFare", "[AgreedFare] > 0");
                table.CheckConstraint("CK_Bookings_Status", "[Status] IN ('Created', 'Assigned', 'InProgress', 'Completed', 'Cancelled')");
                table.ForeignKey(
                    name: "FK_Bookings_Customers_TenantId_CustomerId",
                    columns: x => new { x.TenantId, x.CustomerId },
                    principalTable: "Customers",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Bookings_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_TenantId_CustomerId",
            table: "Bookings",
            columns: new[] { "TenantId", "CustomerId" });

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_TenantId_PlannedStartUtc",
            table: "Bookings",
            columns: new[] { "TenantId", "PlannedStartUtc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Bookings");

        migrationBuilder.DropUniqueConstraint(
            name: "AK_Customers_TenantId_Id",
            table: "Customers");

        migrationBuilder.CreateIndex(
            name: "IX_Customers_TenantId",
            table: "Customers",
            column: "TenantId");
    }
}
