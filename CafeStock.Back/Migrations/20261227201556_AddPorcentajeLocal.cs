using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeStock.Back.Migrations
{
    /// <inheritdoc />
    public partial class AddPorcentajeLocal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A mano: EF proponía renombrar Ventas a PorcentajeLocal, y 11000 € de ventas pasarían a ser un 11000 %.
            migrationBuilder.DropColumn(
                name: "Local",
                table: "GastosMensuales");

            migrationBuilder.DropColumn(
                name: "Ventas",
                table: "GastosMensuales");

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajeLocal",
                table: "GastosMensuales",
                type: "TEXT",
                nullable: false,
                defaultValue: 30m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PorcentajeLocal",
                table: "GastosMensuales");

            migrationBuilder.AddColumn<decimal>(
                name: "Local",
                table: "GastosMensuales",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Ventas",
                table: "GastosMensuales",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
