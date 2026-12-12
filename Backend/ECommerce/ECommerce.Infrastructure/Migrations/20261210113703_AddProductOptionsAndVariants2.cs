using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductOptionsAndVariants2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductVariants_ProductId_Option1ValueId_Option2ValueId",
                table: "ProductVariants");

            migrationBuilder.CreateIndex(
                name: "IX_ProductVariants_ProductId_Option1ValueId_Option2ValueId",
                table: "ProductVariants",
                columns: new[] { "ProductId", "Option1ValueId", "Option2ValueId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductVariants_ProductId_Option1ValueId_Option2ValueId",
                table: "ProductVariants");

            migrationBuilder.CreateIndex(
                name: "IX_ProductVariants_ProductId_Option1ValueId_Option2ValueId",
                table: "ProductVariants",
                columns: new[] { "ProductId", "Option1ValueId", "Option2ValueId" },
                unique: true,
                filter: "[Option2ValueId] IS NOT NULL");
        }
    }
}
