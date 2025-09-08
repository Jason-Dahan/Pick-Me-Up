using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PickMeUp.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileRatingCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RatingCount",
                table: "Profiles",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RatingCount",
                table: "Profiles");
        }
    }
}
