using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gbook.Domain.Migrations
{
    /// <inheritdoc />
    public partial class MIG_DbInit_AllFixedRoleTables_14050217 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ۱. اگر کد DropColumn برای Description وجود دارد، آن را پاک کنید.
            // ۲. اگر کد AddColumn برای DisplayName وجود دارد، آن را هم پاک کنید.

            // ۳. فقط کد تغییر نام زیر را در این بخش قرار دهید:
            migrationBuilder.RenameColumn(
                name: "Description",
                table: "AspNetRoles",
                newName: "DisplayName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ۱. کدهای قبلی (مثل AddColumn) را پاک کنید.

            // ۲. فقط کد برگرداندن تغییر نام زیر را قرار دهید:
            migrationBuilder.RenameColumn(
                name: "DisplayName",
                table: "AspNetRoles",
                newName: "Description");
        }
    }
}
