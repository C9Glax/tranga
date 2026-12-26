using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Manga.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddMangaDownloadLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DownloadLanguage",
                table: "Mangas",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DownloadLanguage",
                table: "Mangas");
        }
    }
}
