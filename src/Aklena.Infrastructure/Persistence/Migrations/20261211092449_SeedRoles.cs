using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aklena.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { new Guid("7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a01"), "7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a01", "Admin", "ADMIN" },
                    { new Guid("7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a02"), "7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a02", "User", "USER" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: new Guid("7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a01"));

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: new Guid("7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a02"));
        }
    }
}
