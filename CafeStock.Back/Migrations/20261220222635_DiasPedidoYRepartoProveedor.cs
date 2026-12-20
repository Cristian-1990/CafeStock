using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeStock.Back.Migrations
{
    /// <inheritdoc />
    public partial class DiasPedidoYRepartoProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DiasPedido",
                table: "Proveedores",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DiasReparto",
                table: "Proveedores",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // Relleno inicial, una sola vez: se deducen los días de reparto del texto libre que ya había
            // ("Martes, Miércoles y Jueves"), para que nadie tenga que marcarlos desde cero. Es solo una
            // sugerencia que se revisa en la ficha del proveedor; a partir de aquí la app decide con el campo
            // DiasReparto, nunca leyendo el texto. LIKE de SQLite ignora mayúsculas en ASCII; "rcoles" y
            // "bado" cubren miércoles y sábado con o sin tilde.
            foreach (var (patron, bit) in new[]
            {
                ("%lunes%", 1), ("%martes%", 2), ("%rcoles%", 4), ("%jueves%", 8),
                ("%viernes%", 16), ("%bado%", 32), ("%domingo%", 64),
            })
            {
                migrationBuilder.Sql(
                    $"UPDATE Proveedores SET DiasReparto = DiasReparto | {bit} WHERE DiaReparto LIKE '{patron}';");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiasPedido",
                table: "Proveedores");

            migrationBuilder.DropColumn(
                name: "DiasReparto",
                table: "Proveedores");
        }
    }
}
