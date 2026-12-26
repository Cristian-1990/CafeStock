using CafeStock.Back.Auth;
using CafeStock.Back.Entity;
using CafeStock.Back.Errors.MovimientosStock;
using CafeStock.Back.Errors.Productos;
using CafeStock.Back.Infrastructure;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Compras.EfCore;
using CafeStock.Back.Repositories.HojasCafe.EfCore;
using CafeStock.Back.Repositories.MovimientosStock.EfCore;
using CafeStock.Back.Repositories.Productos.EfCore;
using CafeStock.Back.Repositories.RegistrosCafe.EfCore;
using CafeStock.Back.Services.Compras;
using CafeStock.Back.Services.HojasCafe;
using CafeStock.Back.Services.MovimientosStock;
using CafeStock.Back.Services.Productos;
using CafeStock.Back.Services.RegistrosCafe;
using CafeStock.Back.Validators.Compras;
using CafeStock.Back.Validators.Productos;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CafeStock.Tests.Services;

/// <summary>
/// Historial de stock con los servicios reales sobre una base temporal: cada sitio que cambia el stock deja su
/// movimiento, y si el movimiento no se puede guardar el stock tampoco cambia.
/// </summary>
[TestFixture]
public class MovimientosStockTest
{
    private sealed class SesionDe(string? nombre) : IUsuarioActual
    {
        public Task<string?> GetNombreAsync() => Task.FromResult(nombre);
    }

    private string _dbPath;
    private string _cs;
    private ProductoService _productos;
    private CompraService _compras;
    private RegistroCafeService _registros;
    private HojaCafeService _hojas;
    private MovimientoStockService _movimientos;

    [SetUp]
    public void Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"cafestock_test_{Guid.NewGuid()}.db");
        _cs = $"Data Source={_dbPath}";
        var sesion = new SesionDe("Marta");
        _productos = new ProductoService(new ProductosEfRepository(_cs), new ValidadorProducto(), sesion);
        _compras = new CompraService(new ComprasEfRepository(_cs), new ValidadorCompra(), _productos, sesion);
        _registros = new RegistroCafeService(new RegistrosCafeEfRepository(_cs), _productos, sesion);
        _hojas = new HojaCafeService(new HojasCafeEfRepository(_cs), _productos);
        _movimientos = new MovimientoStockService(new MovimientosStockEfRepository(_cs), _productos);
    }

    [TearDown]
    public void TearDown()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    private async Task<Producto> Leche(decimal stock = 12) =>
        (await _productos.CreateAsync(new Producto { Nombre = "Leche", StockActual = stock, StockMaximo = 20 })).Value;

    private async Task<Producto> Cafe(decimal stock = 3) =>
        (await _productos.CreateAsync(new Producto
        {
            Nombre = "Brasil", StockActual = stock, StockMaximo = 10, GrupoCafe = GrupoCafe.Casa, FormatoCafe = FormatoCafe.Paquete
        })).Value;

    private static Compra Entrega(int productoId, params int[] cantidades) => new()
    {
        Fecha = DateTime.Now,
        Lineas = cantidades.Select(c => new LineaCompra { ProductoId = productoId, Cantidad = c, PrecioUnitario = 1.1m }).ToList()
    };

    private async Task<IReadOnlyList<MovimientoStock>> Historial(int productoId)
    {
        var movimientos = (await _movimientos.GetPorProductoAsync(productoId)).Value;
        // Se comprueba en todos los tests: la suma del historial es el stock y el último movimiento lo confirma.
        var stock = (await _productos.GetByIdAsync(productoId)).Value.StockActual;
        movimientos.Sum(m => m.Cantidad).Should().Be(stock);
        movimientos[0].StockResultante.Should().Be(stock);
        return movimientos;
    }

    private static (TipoMovimientoStock, decimal, decimal, string?) Datos(MovimientoStock m) =>
        (m.Tipo, m.Cantidad, m.StockResultante, m.Usuario);

    [Test]
    public async Task ProductoNuevo_EmpiezaConUnMovimientoInicial()
    {
        var leche = await Leche();

        Datos((await Historial(leche.Id)).Single()).Should().Be((TipoMovimientoStock.Inicial, 12m, 12m, "Marta"));
    }

    [Test]
    public async Task Recuento_GuardaLaDiferencia()
    {
        var leche = await Leche(12);

        await _productos.ActualizarStockActualAsync(leche.Id, 11);

        Datos((await Historial(leche.Id))[0]).Should().Be((TipoMovimientoStock.Recuento, -1m, 11m, "Marta"));
    }

    [Test]
    public async Task RecuentoConDecimales_LaDiferenciaVaRedondeadaComoElStock()
    {
        var leche = await Leche(2);

        await _productos.ActualizarStockActualAsync(leche.Id, 1.236m);

        Datos((await Historial(leche.Id))[0]).Should().Be((TipoMovimientoStock.Recuento, -0.76m, 1.24m, "Marta"));
    }

    [Test]
    public async Task RecuentoQueCuadra_SeApuntaConCero()
    {
        var leche = await Leche(12);

        await _productos.ActualizarStockActualAsync(leche.Id, 12);

        Datos((await Historial(leche.Id))[0]).Should().Be((TipoMovimientoStock.Recuento, 0m, 12m, "Marta"));
    }

    [Test]
    public async Task RecuentoNegativo_FallaYNoApuntaNada()
    {
        var leche = await Leche(12);

        (await _productos.ActualizarStockActualAsync(leche.Id, -1)).IsFailure.Should().BeTrue();

        (await Historial(leche.Id)).Should().ContainSingle();
    }

    [Test]
    public async Task Recepcion_UnMovimientoPorLinea()
    {
        var leche = await Leche(12);

        await _compras.RecepcionarAsync(Entrega(leche.Id, 6, 2));

        (await Historial(leche.Id)).Take(2).Select(Datos).Should().Equal(
            (TipoMovimientoStock.Recepcion, 2m, 20m, "Marta"),
            (TipoMovimientoStock.Recepcion, 6m, 18m, "Marta"));
    }

    [Test]
    public async Task RecepcionConUnProductoQueNoExiste_NoApuntaNiSumaNada()
    {
        var leche = await Leche(12);
        var entrega = Entrega(leche.Id, 6);
        entrega = entrega with { Lineas = [.. entrega.Lineas, new LineaCompra { ProductoId = 999, Cantidad = 1, PrecioUnitario = 1 }] };

        (await _compras.RecepcionarAsync(entrega)).IsFailure.Should().BeTrue();

        (await Historial(leche.Id)).Should().ContainSingle();
    }

    [Test]
    public async Task ConfirmarRecepcion_ApuntaLoRecibido()
    {
        var leche = await Leche(12);

        await _productos.ConfirmarRecepcionAsync(leche.Id, 3);

        Datos((await Historial(leche.Id))[0]).Should().Be((TipoMovimientoStock.Recepcion, 3m, 15m, "Marta"));
    }

    [Test]
    public async Task CorregirUnaCompra_ApuntaSoloLaDiferencia()
    {
        var leche = await Leche(12);
        var compra = (await _compras.RecepcionarAsync(Entrega(leche.Id, 6))).Value;

        await _compras.ActualizarCantidadLineaAsync(compra.Lineas.Single().Id, 4);

        Datos((await Historial(leche.Id))[0]).Should().Be((TipoMovimientoStock.CorreccionCompra, -2m, 16m, "Marta"));
    }

    [Test]
    public async Task CorreccionQueDejariaStockNegativo_NoApuntaNada()
    {
        var leche = await Leche(1);

        (await _productos.AjustarStockAsync(leche.Id, -5)).IsFailure.Should().BeTrue();

        (await Historial(leche.Id)).Should().ContainSingle();
    }

    [Test]
    public async Task UsarYDeshacerUnCafe_DejaLosDosMovimientos()
    {
        var cafe = await Cafe(3);

        var uso = (await _registros.RegistrarVentaAsync(cafe.Id, "Ana")).Value;
        await _registros.DeshacerVentaAsync(uso.Id);

        (await Historial(cafe.Id)).Take(2).Select(Datos).Should().Equal(
            (TipoMovimientoStock.VentaCafeDeshecha, 1m, 3m, "Marta"),
            (TipoMovimientoStock.VentaCafe, -1m, 2m, "Ana"));
    }

    [Test]
    public async Task UsarUnCafeSinStock_NoApuntaNada()
    {
        var cafe = await Cafe(0);

        (await _registros.RegistrarVentaAsync(cafe.Id, "Ana")).IsFailure.Should().BeTrue();

        (await Historial(cafe.Id)).Should().ContainSingle();
    }

    [Test]
    public async Task RecepcionDeCafe_UnMovimientoPorCafeYNoPorPaquete()
    {
        var cafe = await Cafe(1);

        await _hojas.RecepcionarAsync(Enumerable.Repeat(new NuevoPaqueteCafe(cafe.Id, null), 3).ToArray(), "Luis");

        var historial = await Historial(cafe.Id);
        historial.Should().HaveCount(2);
        Datos(historial[0]).Should().Be((TipoMovimientoStock.RecepcionCafe, 3m, 4m, "Luis"));
    }

    [Test]
    public async Task EditarLaFicha_SoloApuntaSiCambiaElStock()
    {
        var leche = await Leche(12);

        await _productos.UpdateAsync(leche.Id, leche with { Nombre = "Leche entera", StockActualAlLeer = 12 });
        (await Historial(leche.Id)).Should().ContainSingle();

        await _productos.UpdateAsync(leche.Id, leche with { StockActual = 10, StockActualAlLeer = 12 });
        Datos((await Historial(leche.Id))[0]).Should().Be((TipoMovimientoStock.EdicionFicha, -2m, 10m, "Marta"));
    }

    [Test]
    public async Task SinSesion_ElMovimientoSeGuardaSinUsuario()
    {
        var sinSesion = new ProductoService(new ProductosEfRepository(_cs), new ValidadorProducto());

        var leche = (await sinSesion.CreateAsync(new Producto { Nombre = "Leche", StockActual = 1, StockMaximo = 2 })).Value;

        (await Historial(leche.Id)).Single().Usuario.Should().BeNull();
    }

    [Test]
    public async Task ElContenedorDeLaApp_CreaLosServiciosAunqueNadieRegistreElUsuario()
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddCafeStockIdentity(_cs);
        servicios.AddCafeStockBack(_cs);
        await using var proveedor = servicios.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var ambito = proveedor.CreateAsyncScope();

        var leche = (await ambito.ServiceProvider.GetRequiredService<IProductoService>()
            .CreateAsync(new Producto { Nombre = "Leche", StockActual = 1, StockMaximo = 2 })).Value;
        var historial = await ambito.ServiceProvider.GetRequiredService<IMovimientoStockService>().GetPorProductoAsync(leche.Id);

        historial.Value.Should().ContainSingle();
    }

    // ---- O las dos cosas o ninguna ----

    [TestCase("recuento")]
    [TestCase("recuento que cuadra")]
    [TestCase("recepción")]
    [TestCase("confirmar recepción")]
    [TestCase("corrección")]
    [TestCase("usar café")]
    [TestCase("deshacer café")]
    [TestCase("recepción de café")]
    [TestCase("ficha")]
    [TestCase("crear")]
    public async Task SiElMovimientoNoSeGuarda_NoCambiaNada(string caso)
    {
        var cafe = await Cafe(3);
        var uso = (await _registros.RegistrarVentaAsync(cafe.Id, "Ana")).Value; // quedan 2
        await using (var contexto = new AppDbContext(_cs))
            await contexto.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER falla BEFORE INSERT ON MovimientosStock BEGIN SELECT RAISE(ABORT, 'fallo de prueba'); END;");

        var fallo = caso switch
        {
            "recuento" => (await _productos.ActualizarStockActualAsync(cafe.Id, 9)).IsFailure,
            "recuento que cuadra" => (await _productos.ActualizarStockActualAsync(cafe.Id, 2)).IsFailure,
            "recepción" => (await _compras.RecepcionarAsync(Entrega(cafe.Id, 5))).IsFailure,
            "confirmar recepción" => (await _productos.ConfirmarRecepcionAsync(cafe.Id, 5)).IsFailure,
            "corrección" => (await _productos.AjustarStockAsync(cafe.Id, -1)).IsFailure,
            "usar café" => (await _registros.RegistrarVentaAsync(cafe.Id, "Ana")).IsFailure,
            "deshacer café" => (await _registros.DeshacerVentaAsync(uso.Id)).IsFailure,
            "recepción de café" => (await _hojas.RecepcionarAsync([new NuevoPaqueteCafe(cafe.Id, null)], "Ana")).IsFailure,
            "ficha" => (await _productos.UpdateAsync(cafe.Id, cafe with { StockActual = 7 })).IsFailure,
            "crear" => (await _productos.CreateAsync(new Producto { Nombre = "Nata", StockActual = 1, StockMaximo = 2 })).IsFailure,
            _ => throw new ArgumentOutOfRangeException(nameof(caso))
        };

        fallo.Should().BeTrue();
        await using var despues = new AppDbContext(_cs);
        (await despues.Productos.SingleAsync()).StockActual.Should().Be(2m);
        (await despues.MovimientosStock.CountAsync()).Should().Be(2);
        (await despues.Compras.CountAsync()).Should().Be(0);
        (await despues.RegistrosCafe.CountAsync()).Should().Be(1);
    }

    [Test]
    public async Task CambiosALaVez_ElHistorialSigueCuadrando()
    {
        var leche = await Leche(12);

        await Task.WhenAll(Enumerable.Range(1, 8).Select(i => i % 2 == 0
            ? (Task)_productos.ActualizarStockActualAsync(leche.Id, 10 + i)
            : _productos.AjustarStockAsync(leche.Id, -1)));

        (await Historial(leche.Id)).Should().HaveCount(9);
    }

    // ---- Borrar y leer ----

    [Test]
    public async Task BorrarUnProductoSinCompras_SigueSiendoPosibleYSeLlevaSuHistorial()
    {
        var leche = await Leche();
        await _productos.ActualizarStockActualAsync(leche.Id, 5);

        (await _productos.DeleteAsync(leche.Id)).IsSuccess.Should().BeTrue();

        await using var contexto = new AppDbContext(_cs);
        (await contexto.MovimientosStock.CountAsync()).Should().Be(0);
    }

    [Test]
    public async Task Leer_DevuelveSoloLosUltimosDeEseProducto()
    {
        var leche = await Leche(12);
        await Cafe();
        await _productos.ActualizarStockActualAsync(leche.Id, 11);
        await _productos.ActualizarStockActualAsync(leche.Id, 9);

        var ultimos = (await _movimientos.GetPorProductoAsync(leche.Id, 2)).Value;

        ultimos.Select(m => m.Cantidad).Should().Equal(-2m, -1m);
    }

    [Test]
    public async Task Leer_ProductoQueNoExisteOCantidadCero_DevuelveFailure()
    {
        var leche = await Leche();

        (await _movimientos.GetPorProductoAsync(999)).Error.Should().BeOfType<ProductoError.NotFound>();
        (await _movimientos.GetPorProductoAsync(leche.Id, 0)).Error.Should().BeOfType<MovimientoStockError.Validation>();
    }
}
