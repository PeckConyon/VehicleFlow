using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleFlow.Dispatch.Api.Migrations;

/// <inheritdoc />
public partial class _20261217101153_InitialDispatch : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DispatchBookings",
            columns: table => new
            {
                TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PickupDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                DropOffDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                PlannedStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                PlannedEndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                AgreedFare = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                AggregateVersion = table.Column<long>(type: "bigint", nullable: false),
                Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DispatchBookings", x => new { x.TenantId, x.BookingId });
            });

        migrationBuilder.CreateTable(
            name: "InboxMessages",
            columns: table => new
            {
                ConsumerName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Topic = table.Column<string>(type: "nvarchar(249)", maxLength: 249, nullable: false),
                Partition = table.Column<int>(type: "int", nullable: false),
                Offset = table.Column<long>(type: "bigint", nullable: false),
                ProcessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Disposition = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InboxMessages", x => new { x.ConsumerName, x.TenantId, x.EventId });
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DispatchBookings");

        migrationBuilder.DropTable(
            name: "InboxMessages");
    }
}
