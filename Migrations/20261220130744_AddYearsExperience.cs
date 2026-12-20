using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recrutement.Migrations
{
    /// <inheritdoc />
    public partial class AddYearsExperience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "YearsExperience",
                table: "JobApplications",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "YearsExperience",
                table: "JobApplications");
        }
    }
}
