using CafeStock.Back.Entity;
using CafeStock.Back.Infrastructure;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.MovimientosStock.EfCore;
using CafeStock.Back.Repositories.Productos.EfCore;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CafeStock.Tests.Infrastructure;

/// <summary>La migración del historial sobre una base que ya tiene datos: no pierde nada y se puede volver atrás.</summary>
[TestFixture]
public class MovimientosStockMigracionTest
{
    private const string MigracionAnterior = "20261220222635_DiasPedidoYRepartoProveedor";

    private string _dbPath;
    private string _connectionString;

    [SetUp]
    public async Task Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"cafestock_test_{Guid.NewGuid()}.db");
        _connectionString = $"Data Source={_dbPath}";

        using var contexto = new AppDbContext(_connectionString);
        await contexto.GetService<IMigrator>().MigrateAsync(MigracionAnterior);
        // Productos con SQL (el código actual ya apunta movimientos y aquí la tabla aún no existe).
        foreach (var (nombre, stock) in new[] { ("Harina", "2.5"), ("Leche", "12.0"), ("Nata", "0.0") })
            await contexto.Database.ExecuteSqlInterpolatedAsync(
                $"""
                 INSERT INTO Productos (Nombre, StockActual, StockMaximo, Unidad, Descripcion, ImagenUrl, PrecioUnitario,
                     SeguimientoIndividual, AplicaConciliacionTpv, OrdenEnPasillo, EsFrontalPasillo, Seccion, Pais, Region,
                     Finca, Altitud, Variedad, Proceso, NotasCata, GrupoCafe, FormatoCafe)
                 VALUES ({nombre}, {stock}, '20.0', 0, '', '', '1.5', 0, 0, 0, 0, 0, '', '', '', '', '', '', '', 0, 0)
                 """);
        contexto.Compras.Add(new CompraEntity
        {
            Fecha = new DateTime(2026, 11, 1),
            Lineas = [new LineaCompraEntity { ProductoId = 2, Cantidad = 6, PrecioUnitario = 1.1m }]
        });
        await contexto.SaveChangesAsync();
    }

    [TearDown]
    public void TearDown()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    [Test]
    public async Task Migrar_ConservaLosDatosYDaUnMovimientoInicialACadaProducto()
    {
        await DatabaseInitializer.EnsureInitializedAsync(_connectionString);

        using var contexto = new AppDbContext(_connectionString);
        (await contexto.Productos.OrderBy(p => p.Id).Select(p => p.StockActual).ToListAsync()).Should().Equal(2.5m, 12m, 0m);
        (await contexto.LineasCompra.SingleAsync()).Cantidad.Should().Be(6);

        var movimientos = await contexto.MovimientosStock.OrderBy(m => m.ProductoId).ToListAsync();
        movimientos.Select(m => m.Cantidad).Should().Equal(2.5m, 12m, 0m);
        movimientos.Should().OnlyContain(m => m.Tipo == TipoMovimientoStock.Inicial && m.StockResultante == m.Cantidad && m.Usuario == null);
        movimientos.Should().OnlyContain(m => m.Fecha > DateTime.Now.AddMinutes(-5) && m.Fecha <= DateTime.Now);
    }

    [Test]
    public async Task Migrar_ElPrimerRecuentoDeUnProductoAntiguoGuardaLaDiferencia()
    {
        await DatabaseInitializer.EnsureInitializedAsync(_connectionString);

        var recuento = await new ProductosEfRepository(_connectionString).ActualizarStockActualAsync(2, 11m, "Ana");

        recuento.IsSuccess.Should().BeTrue();
        var movimientos = (await new MovimientosStockEfRepository(_connectionString).GetPorProductoAsync(2, 10)).Value;
        movimientos.Select(m => (m.Tipo, m.Cantidad, m.StockResultante)).Should().Equal(
            (TipoMovimientoStock.Recuento, -1m, 11m),
            (TipoMovimientoStock.Inicial, 12m, 12m));
    }

    [Test]
    public async Task VolverAtras_SoloQuitaElHistorial()
    {
        await DatabaseInitializer.EnsureInitializedAsync(_connectionString);

        using var contexto = new AppDbContext(_connectionString);
        await contexto.GetService<IMigrator>().MigrateAsync(MigracionAnterior);

        (await contexto.Productos.OrderBy(p => p.Id).Select(p => p.StockActual).ToListAsync()).Should().Equal(2.5m, 12m, 0m);
        (await contexto.LineasCompra.CountAsync()).Should().Be(1);
        (await contexto.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sqlite_master WHERE name = 'MovimientosStock'").SingleAsync())
            .Should().Be(0);
    }
}
