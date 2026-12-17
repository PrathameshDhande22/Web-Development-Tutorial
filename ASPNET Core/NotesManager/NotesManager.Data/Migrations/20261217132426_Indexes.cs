using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NotesManager.Data.Migrations
{
    /// <inheritdoc />
    public partial class Indexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notes_UserId",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_NoteHistory_NoteId",
                table: "NoteHistory");

            migrationBuilder.DropIndex(
                name: "IX_NoteAttachments_Noteid",
                table: "NoteAttachments");

            migrationBuilder.CreateIndex(
                name: "IX_Notes_UserId_Pinned",
                table: "Notes",
                columns: new[] { "UserId", "Pinned" });

            migrationBuilder.CreateIndex(
                name: "IX_NoteHistory_NoteId_CreatedAt",
                table: "NoteHistory",
                columns: new[] { "NoteId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NoteAttachments_Noteid_CreatedAt",
                table: "NoteAttachments",
                columns: new[] { "Noteid", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Category_Name",
                table: "Category",
                column: "Name",
                unique: true,
                filter: "[DeletedAt] is NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notes_UserId_Pinned",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_NoteHistory_NoteId_CreatedAt",
                table: "NoteHistory");

            migrationBuilder.DropIndex(
                name: "IX_NoteAttachments_Noteid_CreatedAt",
                table: "NoteAttachments");

            migrationBuilder.DropIndex(
                name: "IX_Category_Name",
                table: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Notes_UserId",
                table: "Notes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_NoteHistory_NoteId",
                table: "NoteHistory",
                column: "NoteId");

            migrationBuilder.CreateIndex(
                name: "IX_NoteAttachments_Noteid",
                table: "NoteAttachments",
                column: "Noteid");
        }
    }
}
