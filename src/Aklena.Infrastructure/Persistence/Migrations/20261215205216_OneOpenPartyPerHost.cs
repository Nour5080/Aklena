using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aklena.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OneOpenPartyPerHost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Parties_OneOpenPerHost",
                table: "Parties",
                column: "HostUserId",
                unique: true,
                filter: "[Status] = N'Open'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Parties_OneOpenPerHost",
                table: "Parties");
        }
    }
}
