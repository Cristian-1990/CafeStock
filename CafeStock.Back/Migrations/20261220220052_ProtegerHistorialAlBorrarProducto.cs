using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeStock.Back.Migrations
{
    /// <inheritdoc />
    public partial class ProtegerHistorialAlBorrarProducto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LineasCompra_Productos_ProductoId",
                table: "LineasCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_RegistrosCafe_Productos_ProductoId",
                table: "RegistrosCafe");

            migrationBuilder.AddForeignKey(
                name: "FK_LineasCompra_Productos_ProductoId",
                table: "LineasCompra",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RegistrosCafe_Productos_ProductoId",
                table: "RegistrosCafe",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LineasCompra_Productos_ProductoId",
                table: "LineasCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_RegistrosCafe_Productos_ProductoId",
                table: "RegistrosCafe");

            migrationBuilder.AddForeignKey(
                name: "FK_LineasCompra_Productos_ProductoId",
                table: "LineasCompra",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RegistrosCafe_Productos_ProductoId",
                table: "RegistrosCafe",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
