using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VehicleFlow.Booking.Api.Migrations;

/// <inheritdoc />
public partial class _20261211074824_AddTenants : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tenants",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tenants", x => x.Id);
            });

        migrationBuilder.InsertData(
            table: "Tenants",
            columns: new[] { "Id", "Name" },
            values: new object[,]
            {
                { new Guid("11111111-1111-1111-1111-111111111111"), "Development Tenant" },
                { new Guid("22222222-2222-2222-2222-222222222222"), "Second Transport Company" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Customers_TenantId",
            table: "Customers",
            column: "TenantId");

        migrationBuilder.AddForeignKey(
            name: "FK_Customers_Tenants_TenantId",
            table: "Customers",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Customers_Tenants_TenantId",
            table: "Customers");

        migrationBuilder.DropTable(
            name: "Tenants");

        migrationBuilder.DropIndex(
            name: "IX_Customers_TenantId",
            table: "Customers");
    }
}
