using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureMetadataReviewSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddSuspiciousInstructionFlag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasSuspiciousInstruction",
                table: "MetadataRecords",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasSuspiciousInstruction",
                table: "MetadataRecords");
        }
    }
}
