using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PooshakAhmadi.Domain.Migrations
{
    /// <inheritdoc />
    public partial class BL09_SaleModes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItems_Quantity",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "UX_CustomerShoppingCartItems_Cart_Variant",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomerShoppingCartItems_Quantity",
                table: "CustomerShoppingCartItems");

            migrationBuilder.AddColumn<decimal>(
                name: "WholesaleUnitPrice",
                table: "ProductVariants",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RetailSaleEnabled",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "WholesaleMinimumQuantity",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PackTitle",
                table: "OrderItems",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SaleMode",
                table: "OrderItems",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "ProductVariantId",
                table: "CustomerShoppingCartItems",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "SaleMode",
                table: "CustomerShoppingCartItems",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "SalePackId",
                table: "CustomerShoppingCartItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsWholesaleApproved",
                table: "Customers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "OrderItemComponents",
                columns: table => new
                {
                    OrderItemId = table.Column<int>(type: "int", nullable: false),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    SKU = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WarehouseInventoryId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItemComponents", x => new { x.OrderItemId, x.ProductVariantId });
                    table.CheckConstraint("CK_OrderItemComponents_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_OrderItemComponents_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderItemComponents_WarehouseInventories_WarehouseInventoryId",
                        column: x => x.WarehouseInventoryId,
                        principalTable: "WarehouseInventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductSalePacks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductSalePacks", x => x.Id);
                    table.CheckConstraint("CK_ProductSalePacks_Price", "[Price] > 0");
                    table.ForeignKey(
                        name: "FK_ProductSalePacks_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductSalePackComponents",
                columns: table => new
                {
                    ProductSalePackId = table.Column<int>(type: "int", nullable: false),
                    ProductVariantId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductSalePackComponents", x => new { x.ProductSalePackId, x.ProductVariantId });
                    table.CheckConstraint("CK_ProductSalePackComponents_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_ProductSalePackComponents_ProductSalePacks_ProductSalePackId",
                        column: x => x.ProductSalePackId,
                        principalTable: "ProductSalePacks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductSalePackComponents_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItems_Quantity",
                table: "OrderItems",
                sql: "[Quantity] > 0 AND ([SaleMode] = 2 OR [Quantity] <= 100)");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerShoppingCartItems_CustomerShoppingCartId_SalePackId",
                table: "CustomerShoppingCartItems",
                columns: new[] { "CustomerShoppingCartId", "SalePackId" },
                unique: true,
                filter: "[SalePackId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerShoppingCartItems_SalePackId",
                table: "CustomerShoppingCartItems",
                column: "SalePackId");

            migrationBuilder.CreateIndex(
                name: "UX_CustomerShoppingCartItems_Cart_Variant_Mode",
                table: "CustomerShoppingCartItems",
                columns: new[] { "CustomerShoppingCartId", "ProductVariantId", "SaleMode" },
                unique: true,
                filter: "[ProductVariantId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CartItems_SaleSelection",
                table: "CustomerShoppingCartItems",
                sql: "([SaleMode] IN (1,3) AND [ProductVariantId] IS NOT NULL AND [SalePackId] IS NULL) OR ([SaleMode] = 2 AND [ProductVariantId] IS NULL AND [SalePackId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomerShoppingCartItems_Quantity",
                table: "CustomerShoppingCartItems",
                sql: "[Quantity] > 0 AND ([SaleMode] = 2 OR [Quantity] <= 100)");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemComponents_WarehouseInventoryId",
                table: "OrderItemComponents",
                column: "WarehouseInventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSalePackComponents_ProductVariantId",
                table: "ProductSalePackComponents",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSalePacks_ProductId",
                table: "ProductSalePacks",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerShoppingCartItems_ProductSalePacks_SalePackId",
                table: "CustomerShoppingCartItems",
                column: "SalePackId",
                principalTable: "ProductSalePacks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous schema cannot retain BL-09 activity or settings.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [CustomerShoppingCartItems]
                           WHERE [SaleMode] <> 1 OR [SalePackId] IS NOT NULL OR [ProductVariantId] IS NULL
                                 OR [Quantity] NOT BETWEEN 1 AND 100)
                    OR EXISTS (SELECT 1 FROM [CustomerShoppingCartItems]
                               GROUP BY [CustomerShoppingCartId], [ProductVariantId] HAVING COUNT(*) > 1)
                    OR EXISTS (SELECT 1 FROM [OrderItems]
                               WHERE [SaleMode] <> 1 OR [PackTitle] IS NOT NULL OR [Quantity] NOT BETWEEN 1 AND 100)
                    OR EXISTS (SELECT 1 FROM [OrderItemComponents])
                    OR EXISTS (SELECT 1 FROM [ProductSalePacks])
                    OR EXISTS (SELECT 1 FROM [ProductSalePackComponents])
                    OR EXISTS (SELECT 1 FROM [Customers] WHERE [IsWholesaleApproved] = 1)
                    OR EXISTS (SELECT 1 FROM [Products] WHERE [RetailSaleEnabled] = 0 OR [WholesaleMinimumQuantity] IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM [ProductVariants] WHERE [WholesaleUnitPrice] IS NOT NULL)
                BEGIN
                    THROW 51009, N'Rollback blocked. BL-09 data or configuration cannot be represented in the previous schema.', 1;
                END;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_CustomerShoppingCartItems_ProductSalePacks_SalePackId",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropTable(
                name: "OrderItemComponents");

            migrationBuilder.DropTable(
                name: "ProductSalePackComponents");

            migrationBuilder.DropTable(
                name: "ProductSalePacks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItems_Quantity",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_CustomerShoppingCartItems_CustomerShoppingCartId_SalePackId",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropIndex(
                name: "IX_CustomerShoppingCartItems_SalePackId",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropIndex(
                name: "UX_CustomerShoppingCartItems_Cart_Variant_Mode",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CartItems_SaleSelection",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomerShoppingCartItems_Quantity",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropColumn(
                name: "WholesaleUnitPrice",
                table: "ProductVariants");

            migrationBuilder.DropColumn(
                name: "RetailSaleEnabled",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "WholesaleMinimumQuantity",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PackTitle",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "SaleMode",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "SaleMode",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropColumn(
                name: "SalePackId",
                table: "CustomerShoppingCartItems");

            migrationBuilder.DropColumn(
                name: "IsWholesaleApproved",
                table: "Customers");

            migrationBuilder.AlterColumn<int>(
                name: "ProductVariantId",
                table: "CustomerShoppingCartItems",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItems_Quantity",
                table: "OrderItems",
                sql: "[Quantity] BETWEEN 1 AND 100");

            migrationBuilder.CreateIndex(
                name: "UX_CustomerShoppingCartItems_Cart_Variant",
                table: "CustomerShoppingCartItems",
                columns: new[] { "CustomerShoppingCartId", "ProductVariantId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomerShoppingCartItems_Quantity",
                table: "CustomerShoppingCartItems",
                sql: "[Quantity] BETWEEN 1 AND 100");
        }
    }
}
