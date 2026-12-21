using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aklena.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropPartyJoinLock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "JoinLocked",
                table: "Parties");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "JoinLocked",
                table: "Parties",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
