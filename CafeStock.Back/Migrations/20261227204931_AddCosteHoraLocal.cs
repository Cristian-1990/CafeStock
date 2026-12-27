using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeStock.Back.Migrations
{
    /// <inheritdoc />
    public partial class AddCosteHoraLocal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A mano: EF propone renombrar la columna, y el 30 % pasaría a ser 30 € la hora. Con 0 la app pide ponerlo.
            migrationBuilder.DropColumn(name: "PorcentajeLocal", table: "GastosMensuales");
            migrationBuilder.AddColumn<decimal>(name: "CosteHoraLocal", table: "GastosMensuales", type: "TEXT", nullable: false, defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CosteHoraLocal", table: "GastosMensuales");
            migrationBuilder.AddColumn<decimal>(name: "PorcentajeLocal", table: "GastosMensuales", type: "TEXT", nullable: false, defaultValue: 0m);
        }
    }
}
