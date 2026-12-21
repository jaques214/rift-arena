using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RiftARENA.Migrations;

/// <inheritdoc />
public partial class _20261221135606_LinkRiotAccountByPuuid : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Existing rows are keyed by summonerId, which Riot no longer accepts and which can't be
        // converted to a PUUID offline, so those links are dropped and players link again.
        migrationBuilder.Sql("UPDATE Users SET LinkedAccountID = NULL, ContaRiot = NULL;");
        migrationBuilder.Sql("DELETE FROM LinkedAccounts;");

        migrationBuilder.RenameColumn(
            name: "ID",
            table: "LinkedAccounts",
            newName: "Puuid");

        migrationBuilder.AddColumn<string>(
            name: "GameName",
            table: "LinkedAccounts",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TagLine",
            table: "LinkedAccounts",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "GameName",
            table: "LinkedAccounts");

        migrationBuilder.DropColumn(
            name: "TagLine",
            table: "LinkedAccounts");

        migrationBuilder.RenameColumn(
            name: "Puuid",
            table: "LinkedAccounts",
            newName: "ID");
    }
}
