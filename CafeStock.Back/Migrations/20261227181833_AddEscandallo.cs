using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeStock.Back.Migrations
{
    /// <inheritdoc />
    public partial class AddEscandallo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnlacesIngrediente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", nullable: false),
                    Unidad = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: true),
                    ContenidoPorUnidad = table.Column<decimal>(type: "TEXT", nullable: false),
                    SinCoste = table.Column<bool>(type: "INTEGER", nullable: false),
                    Clave = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnlacesIngrediente", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnlacesIngrediente_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PreciosVentaReceta",
                columns: table => new
                {
                    RecetaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Precio = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreciosVentaReceta", x => x.RecetaId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnlacesIngrediente_Clave_Unidad",
                table: "EnlacesIngrediente",
                columns: new[] { "Clave", "Unidad" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnlacesIngrediente_ProductoId",
                table: "EnlacesIngrediente",
                column: "ProductoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EnlacesIngrediente");

            migrationBuilder.DropTable(
                name: "PreciosVentaReceta");
        }
    }
}
