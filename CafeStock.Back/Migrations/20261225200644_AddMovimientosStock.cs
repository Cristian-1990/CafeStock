using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeStock.Back.Migrations
{
    /// <summary>
    /// Historial de movimientos de stock. Solo añade: crea la tabla y un movimiento inicial por producto, sin tocar
    /// ninguna tabla que ya exista.
    /// </summary>
    public partial class AddMovimientosStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MovimientosStock",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    Cantidad = table.Column<decimal>(type: "TEXT", nullable: false),
                    StockResultante = table.Column<decimal>(type: "TEXT", nullable: false),
                    Usuario = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosStock", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosStock_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_ProductoId",
                table: "MovimientosStock",
                column: "ProductoId");

            // Punto de partida de los productos que ya existen: 0 = TipoMovimientoStock.Inicial. El stock se copia tal
            // cual está guardado y la fecha lleva el formato y la hora local que usa EF en el resto de tablas.
            migrationBuilder.Sql("""
                INSERT INTO MovimientosStock (ProductoId, Fecha, Tipo, Cantidad, StockResultante, Usuario)
                SELECT Id, strftime('%Y-%m-%d %H:%M:%S', 'now', 'localtime'), 0, StockActual, StockActual, NULL
                FROM Productos;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MovimientosStock");
        }
    }
}
