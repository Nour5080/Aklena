using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aklena.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DishMeals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Meals",
                table: "Dishes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // The dishes already here (D-87): 1 = breakfast, 2 = lunch, 4 = dinner. The two desserts stay at 0.
            SetMeals(migrationBuilder, 1 | 4,
                "home-bissara", "home-eggs-basterma", "home-eggah", "53030", "53026", "53025", "52963");
            SetMeals(migrationBuilder, 2 | 4,
                "home-hawawshi", "home-alexandrian-liver", "home-grilled-kofta", "home-chicken-pane",
                "home-bechamel-pasta", "home-lentil-soup", "home-orzo-soup",
                "53264", "53028", "53027", "53311", "52838", "52945");
            SetMeals(migrationBuilder, 2,
                "home-mahshi-cabbage", "home-grape-leaves", "home-mahshi-mixed", "home-stuffed-pigeon", "home-mombar",
                "home-bamia", "home-peas-carrots", "home-white-beans", "home-black-eyed-peas", "home-spinach",
                "home-taro", "home-moussaka", "home-potato-chicken-tray", "home-roqaq", "home-roz-meammar",
                "home-rice-kofta", "home-oxtail", "home-beef-onions", "home-sayadeya", "home-singari",
                "53252", "53031", "53029", "53220");
        }

        // EXEC: in a generated script, SQL Server would otherwise check the UPDATE before the column exists.
        private static void SetMeals(MigrationBuilder migrationBuilder, int meals, params string[] externalIds) =>
            migrationBuilder.Sql(
                $"EXEC(N'UPDATE [Dishes] SET [Meals] = {meals} WHERE [ExternalId] IN (''{string.Join("'', ''", externalIds)}'')')");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Meals",
                table: "Dishes");
        }
    }
}
