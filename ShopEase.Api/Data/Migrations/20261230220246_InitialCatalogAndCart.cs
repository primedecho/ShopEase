using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopEase.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261230220246_InitialCatalogAndCart : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "CatalogProducts",
            columns: table => new
            {
                ProductID = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Category = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CatalogProducts", x => x.ProductID);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                CartItemId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                CartKey = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                ProductID = table.Column<int>(type: "int", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.CartItemId);
                table.ForeignKey(
                    name: "FK_Products_CatalogProducts_ProductID",
                    column: x => x.ProductID,
                    principalTable: "CatalogProducts",
                    principalColumn: "ProductID",
                    onDelete: ReferentialAction.Restrict);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_CatalogProducts_Category",
            table: "CatalogProducts",
            column: "Category");

        migrationBuilder.CreateIndex(
            name: "IX_CatalogProducts_Name",
            table: "CatalogProducts",
            column: "Name");

        migrationBuilder.CreateIndex(
            name: "IX_Products_CartKey",
            table: "Products",
            column: "CartKey");

        migrationBuilder.CreateIndex(
            name: "IX_Products_CartKey_ProductID",
            table: "Products",
            columns: new[] { "CartKey", "ProductID" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Products_ProductID",
            table: "Products",
            column: "ProductID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Products");

        migrationBuilder.DropTable(
            name: "CatalogProducts");
    }
}
