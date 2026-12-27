using CafeStock.Back.Entity;
using CafeStock.Back.Infrastructure;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Escandallos.EfCore;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeStock.Tests.Infrastructure;

[TestFixture]
public class GastosMigracionTest
{
    private string _dbPath;

    [SetUp]
    public void Setup() => _dbPath = Path.Combine(Path.GetTempPath(), $"cafestock_test_{Guid.NewGuid()}.db");

    [TearDown]
    public void TearDown()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    [Test]
    public async Task Migrar_ElPersonalDelMesNoSeConvierteEnPrecioPorHora()
    {
        var conexion = $"Data Source={_dbPath}";
        using (var contexto = new AppDbContext(conexion))
        {
            await contexto.GetService<IMigrator>().MigrateAsync("20261227191001_AddGastosMensuales");
            await contexto.Database.ExecuteSqlRawAsync(
                "INSERT INTO GastosMensuales (Id, Personal, Local, Ventas) VALUES (1, '4000.5', '1500.0', '11000.0')");
        }

        await DatabaseInitializer.EnsureInitializedAsync(conexion);

        var repositorio = new EscandallosEfRepository(conexion);
        (await repositorio.GetGastosAsync()).Should().BeNull("4000 € al mes no son 4000 € la hora: se vuelven a pedir");
        (await repositorio.GuardarGastosAsync(new GastosMensuales { CosteHora = 18m })).IsSuccess.Should().BeTrue();
    }
}
