using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gbook.Domain.Migrations
{
    /// <inheritdoc />
    public partial class MIG_AddTable_SiteSettings_14050303 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupportPhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DeveloperName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StoreVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    StoreLogoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EnamadImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SamandehiImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FestivalImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteSettings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiteSettings");
        }
    }
}
