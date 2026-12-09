using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Regneraeven.Web.Data.Migrations
{
    /// <summary>
    /// "Mit værelse" with themes and animals replaces the old room (one thing per slot, 43 things). The old things don't
    /// exist any more, so every child gets back the gold they spent on them and starts in the new starter room.
    /// The refund is written into the room ({"v":3,"refund":…}) so the room page can tell the child once.
    /// (Room's longer max length needs no change in SQLite.)
    /// </summary>
    public partial class RoomThemes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "Profiles" SET
                    "Gold" = "Gold" + COALESCE((SELECT SUM(r."Price") FROM "RoomPurchases" r WHERE r."ProfileId" = "Profiles"."Id"), 0),
                    "Room" = CASE
                        WHEN COALESCE((SELECT SUM(r."Price") FROM "RoomPurchases" r WHERE r."ProfileId" = "Profiles"."Id"), 0) > 0
                        THEN '{"v":3,"refund":' || (SELECT SUM(r."Price") FROM "RoomPurchases" r WHERE r."ProfileId" = "Profiles"."Id") || '}'
                        ELSE NULL END;
                DELETE FROM "RoomPurchases";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The old room's things are gone and their gold has been given back – nothing to undo.
        }
    }
}
