using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeStock.Back.Migrations
{
    /// <inheritdoc />
    public partial class AddCosteHora : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A mano: EF propone renombrar Personal a CosteHora, y 4000 € al mes pasarían a ser 4000 € la hora.
            // Un gasto mensual no se puede convertir en precio por hora: se vacía y la app pide ponerlos.
            migrationBuilder.Sql("DELETE FROM GastosMensuales;");
            migrationBuilder.DropColumn(name: "Personal", table: "GastosMensuales");
            migrationBuilder.DropColumn(name: "Local", table: "GastosMensuales");
            migrationBuilder.DropColumn(name: "Ventas", table: "GastosMensuales");
            migrationBuilder.AddColumn<decimal>(name: "CosteHora", table: "GastosMensuales", type: "TEXT", nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "PorcentajeLocal", table: "GastosMensuales", type: "TEXT", nullable: false, defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM GastosMensuales;");
            migrationBuilder.DropColumn(name: "CosteHora", table: "GastosMensuales");
            migrationBuilder.DropColumn(name: "PorcentajeLocal", table: "GastosMensuales");
            migrationBuilder.AddColumn<decimal>(name: "Personal", table: "GastosMensuales", type: "TEXT", nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "Local", table: "GastosMensuales", type: "TEXT", nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "Ventas", table: "GastosMensuales", type: "TEXT", nullable: false, defaultValue: 0m);
        }
    }
}
