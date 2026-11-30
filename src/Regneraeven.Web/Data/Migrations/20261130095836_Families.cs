using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Regneraeven.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class Families : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OwnerId",
                table: "Profiles",
                newName: "MemberId");

            migrationBuilder.RenameIndex(
                name: "IX_Profiles_OwnerId",
                table: "Profiles",
                newName: "IX_Profiles_MemberId");

            migrationBuilder.AddColumn<string>(
                name: "FamilyId",
                table: "Profiles",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Profiles_FamilyId",
                table: "Profiles",
                column: "FamilyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Profiles_FamilyId",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "FamilyId",
                table: "Profiles");

            migrationBuilder.RenameColumn(
                name: "MemberId",
                table: "Profiles",
                newName: "OwnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Profiles_MemberId",
                table: "Profiles",
                newName: "IX_Profiles_OwnerId");
        }
    }
}
