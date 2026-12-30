using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RiftARENA.Migrations;

/// <inheritdoc />
public partial class _20261226193156_AddRoundRobin : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Format",
            table: "Tournaments",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<byte[]>(
            name: "Version",
            table: "Tournaments",
            type: "rowversion",
            rowVersion: true,
            nullable: true);

        // UpdateCreatev5 created this column without IDENTITY, so no placement could be inserted. It can't be
        // altered into one; nothing refers to the IDs, so the column is replaced and existing rows renumbered.
        migrationBuilder.DropPrimaryKey(
            name: "PK_TeamTournaments",
            table: "TeamTournaments");

        migrationBuilder.DropColumn(
            name: "Id",
            table: "TeamTournaments");

        migrationBuilder.AddColumn<int>(
            name: "Id",
            table: "TeamTournaments",
            type: "int",
            nullable: false)
            .Annotation("SqlServer:Identity", "1, 1");

        migrationBuilder.AddPrimaryKey(
            name: "PK_TeamTournaments",
            table: "TeamTournaments",
            column: "Id");

        migrationBuilder.CreateTable(
            name: "Matches",
            columns: table => new
            {
                MatchId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TournamentId = table.Column<int>(type: "int", nullable: false),
                Round = table.Column<int>(type: "int", nullable: false),
                IsPlayoff = table.Column<bool>(type: "bit", nullable: false),
                TeamAId = table.Column<int>(type: "int", nullable: true),
                TeamAName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                TeamATag = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                TeamBId = table.Column<int>(type: "int", nullable: true),
                TeamBName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                TeamBTag = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                Winner = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Matches", x => x.MatchId);
                table.ForeignKey(
                    name: "FK_Matches_Teams_TeamAId",
                    column: x => x.TeamAId,
                    principalTable: "Teams",
                    principalColumn: "TeamId");
                table.ForeignKey(
                    name: "FK_Matches_Teams_TeamBId",
                    column: x => x.TeamBId,
                    principalTable: "Teams",
                    principalColumn: "TeamId");
                table.ForeignKey(
                    name: "FK_Matches_Tournaments_TournamentId",
                    column: x => x.TournamentId,
                    principalTable: "Tournaments",
                    principalColumn: "TournamentId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Matches_TeamAId",
            table: "Matches",
            column: "TeamAId");

        migrationBuilder.CreateIndex(
            name: "IX_Matches_TeamBId",
            table: "Matches",
            column: "TeamBId");

        migrationBuilder.CreateIndex(
            name: "IX_Matches_TournamentId_Round_TeamAId_TeamBId",
            table: "Matches",
            columns: new[] { "TournamentId", "Round", "TeamAId", "TeamBId" },
            unique: true,
            filter: "[TeamAId] IS NOT NULL AND [TeamBId] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // TeamTournaments.Id keeps its IDENTITY: the earlier migrations' model already expects it.
        migrationBuilder.DropTable(
            name: "Matches");

        migrationBuilder.DropColumn(
            name: "Format",
            table: "Tournaments");

        migrationBuilder.DropColumn(
            name: "Version",
            table: "Tournaments");
    }
}
