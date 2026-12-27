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
            // A mano: EF propone renombrar Local a PorcentajeLocal, y 1500 € de local pasarían a ser un 1500 %.
            migrationBuilder.DropColumn(
                name: "Local",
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
        }
    }
}
