using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleFlow.Booking.Api.Migrations;

/// <inheritdoc />
public partial class _20261211112446_AddTransactionalOutbox : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "AggregateVersion",
            table: "Bookings",
            type: "bigint",
            nullable: false,
            defaultValue: 1L);

        migrationBuilder.CreateTable(
            name: "OutboxMessages",
            columns: table => new
            {
                Sequence = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AggregateVersion = table.Column<long>(type: "bigint", nullable: false),
                EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SchemaVersion = table.Column<int>(type: "int", nullable: false),
                Topic = table.Column<string>(type: "nvarchar(249)", maxLength: 249, nullable: false),
                MessageKey = table.Column<string>(type: "nvarchar(73)", maxLength: 73, nullable: false),
                Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutboxMessages", x => x.Sequence);
                table.CheckConstraint("CK_OutboxMessages_PayloadJson", "ISJSON([Payload]) = 1");
            });

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_EventId",
            table: "OutboxMessages",
            column: "EventId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_PendingSequence",
            table: "OutboxMessages",
            column: "Sequence",
            filter: "[PublishedAtUtc] IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_TenantId_BookingId_AggregateVersion",
            table: "OutboxMessages",
            columns: new[] { "TenantId", "BookingId", "AggregateVersion" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OutboxMessages");

        migrationBuilder.DropColumn(
            name: "AggregateVersion",
            table: "Bookings");
    }
}
