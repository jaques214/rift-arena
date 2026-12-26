using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RiftARENA.Migrations;

/// <inheritdoc />
public partial class _20261222212124_TrackUploads : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Uploads",
            columns: table => new
            {
                FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                UserID = table.Column<int>(type: "int", nullable: false),
                UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Uploads", x => x.FileName);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Uploads_UploadedAt",
            table: "Uploads",
            column: "UploadedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Uploads_UserID",
            table: "Uploads",
            column: "UserID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Uploads");
    }
}
