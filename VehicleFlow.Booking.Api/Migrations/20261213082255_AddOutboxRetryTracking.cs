using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleFlow.Booking.Api.Migrations;

/// <inheritdoc />
public partial class _20261213082255_AddOutboxRetryTracking : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AttemptCount",
            table: "OutboxMessages",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "LastAttemptAtUtc",
            table: "OutboxMessages",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "LastError",
            table: "OutboxMessages",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "NextAttemptAtUtc",
            table: "OutboxMessages",
            type: "datetime2",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AttemptCount",
            table: "OutboxMessages");

        migrationBuilder.DropColumn(
            name: "LastAttemptAtUtc",
            table: "OutboxMessages");

        migrationBuilder.DropColumn(
            name: "LastError",
            table: "OutboxMessages");

        migrationBuilder.DropColumn(
            name: "NextAttemptAtUtc",
            table: "OutboxMessages");
    }
}
