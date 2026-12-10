using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Regneraeven.Web.Data.Migrations
{
    /// <summary>
    /// Themes in "Mit værelse" became free – only the things and animals put in the room cost gold. Children who bought
    /// a theme get the gold back (logged in "Seneste XP"), and the theme purchases are removed. Also "Opgavesæt": goals
    /// a grown-up sets for a child, with bonus gold.
    /// </summary>
    public partial class FreeThemesAndTaskSets : Migration
    {
        private const string Themes = "('nordisk', 'scifi', 'sport', 'girlie', 'legende')";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                INSERT INTO "XpEvents" ("ProfileId", "Amount", "Gold", "Reason", "At")
                    SELECT r."ProfileId", 0, SUM(r."Price"), '🎨 Temaerne er nu gratis – guldet for dine temaer er givet tilbage', strftime('%Y-%m-%d %H:%M:%S', 'now')
                    FROM "RoomPurchases" r WHERE r."ItemId" IN {Themes} GROUP BY r."ProfileId" HAVING SUM(r."Price") > 0;
                UPDATE "Profiles" SET "Gold" = "Gold" + COALESCE(
                    (SELECT SUM(r."Price") FROM "RoomPurchases" r WHERE r."ProfileId" = "Profiles"."Id" AND r."ItemId" IN {Themes}), 0);
                DELETE FROM "RoomPurchases" WHERE "ItemId" IN {Themes};
                """);

            migrationBuilder.CreateTable(
                name: "TaskSets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProfileId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Goals = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    BonusGold = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskSets_Profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "Profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaskSets_ProfileId_CompletedAt",
                table: "TaskSets",
                columns: new[] { "ProfileId", "CompletedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The gold given back for themes stays with the children – themes are free either way.
            migrationBuilder.DropTable(
                name: "TaskSets");
        }
    }
}
