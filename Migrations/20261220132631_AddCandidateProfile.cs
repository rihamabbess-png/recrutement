using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recrutement.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidateProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AptitudeTestScore",
                table: "JobApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CertificationsCount",
                table: "JobApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CommunicationScore",
                table: "JobApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EducationLevel",
                table: "JobApplications",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InterviewScore",
                table: "JobApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JobRole",
                table: "JobApplications",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviousCompanies",
                table: "JobApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SkillScore",
                table: "JobApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TechnicalTestScore",
                table: "JobApplications",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AptitudeTestScore",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "CertificationsCount",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "CommunicationScore",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "EducationLevel",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "InterviewScore",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "JobRole",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "PreviousCompanies",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "SkillScore",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "TechnicalTestScore",
                table: "JobApplications");
        }
    }
}
