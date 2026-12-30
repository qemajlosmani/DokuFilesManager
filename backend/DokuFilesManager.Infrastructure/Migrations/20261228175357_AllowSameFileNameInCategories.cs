using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DokuFilesManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AllowSameFileNameInCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_files_stored_file_name",
                table: "files");

            // OCR always ran, whatever this setting said. Now that the setting works, keep OCR on
            // unless someone turned it off on purpose.
            migrationBuilder.Sql(
                "UPDATE app_settings SET value = 'true' WHERE key = 'ocr.enabled' AND updated_by_user_id IS NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_files_relative_path",
                table: "files",
                column: "relative_path",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_files_stored_file_name",
                table: "files",
                column: "stored_file_name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_files_relative_path",
                table: "files");

            migrationBuilder.DropIndex(
                name: "IX_files_stored_file_name",
                table: "files");

            migrationBuilder.Sql(
                "UPDATE app_settings SET value = 'false' WHERE key = 'ocr.enabled' AND updated_by_user_id IS NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_files_stored_file_name",
                table: "files",
                column: "stored_file_name",
                unique: true);
        }
    }
}
