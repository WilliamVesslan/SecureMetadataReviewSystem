using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureMetadataReviewSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddSecurityReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SecurityReviewed",
                table: "MetadataRecords",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "SecurityReviewedAt",
                table: "MetadataRecords",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecurityReviewedBy",
                table: "MetadataRecords",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SecurityReviewed",
                table: "MetadataRecords");

            migrationBuilder.DropColumn(
                name: "SecurityReviewedAt",
                table: "MetadataRecords");

            migrationBuilder.DropColumn(
                name: "SecurityReviewedBy",
                table: "MetadataRecords");
        }
    }
}
