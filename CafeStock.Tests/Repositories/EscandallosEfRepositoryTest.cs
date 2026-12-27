using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Escandallos.EfCore;
using CafeStock.Back.Repositories.Productos.EfCore;
using FluentAssertions;

namespace CafeStock.Tests.Repositories;

[TestFixture]
public class EscandallosEfRepositoryTest
{
    private string _dbPath;
    private EscandallosEfRepository _repository;
    private ProductosEfRepository _productos;

    [SetUp]
    public void Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"cafestock_test_{Guid.NewGuid()}.db");
        _repository = new EscandallosEfRepository($"Data Source={_dbPath}");
        _productos = new ProductosEfRepository($"Data Source={_dbPath}");
    }

    [TearDown]
    public void TearDown()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    private async Task<int> CrearProductoAsync(string nombre) =>
        (await _productos.CreateAsync(new Producto { Nombre = nombre, PrecioUnitario = 1m })).Value.Id;

    private static EnlaceIngrediente Enlace(string nombre, int? productoId, decimal contenido = 1000m,
        UnidadReceta unidad = UnidadReceta.Mililitros) =>
        new() { Nombre = nombre, Unidad = unidad, ProductoId = productoId, ContenidoPorUnidad = contenido };

    [Test]
    public async Task GuardarGastos_LaSegundaVezCambiaLosQueHabia()
    {
        (await _repository.GetGastosAsync()).Should().BeNull();

        await _repository.GuardarGastosAsync(new GastosMensuales { Personal = 1m, Local = 2m, Ventas = 3m });
        var nuevos = new GastosMensuales { Personal = 4000.5m, Local = 1500m, Ventas = 11000m, HorasPagadas = 320.5m };
        (await _repository.GuardarGastosAsync(nuevos)).IsSuccess.Should().BeTrue();

        (await _repository.GetGastosAsync()).Should().Be(nuevos);

        await _repository.GuardarGastosAsync(nuevos with { HorasPagadas = null });
        (await _repository.GetGastosAsync())!.HorasPagadas.Should().BeNull("las horas se pueden quitar");
    }

    [Test]
    public async Task GuardarEnlace_ConservaTodosLosCampos()
    {
        var leche = await CrearProductoAsync("Leche entera");

        (await _repository.GuardarEnlaceAsync(Enlace("Leche", leche, 1000.5m))).IsSuccess.Should().BeTrue();
        (await _repository.GuardarEnlaceAsync(new EnlaceIngrediente { Nombre = "Agua", Unidad = UnidadReceta.Mililitros, SinCoste = true }))
            .IsSuccess.Should().BeTrue();

        var enlaces = await _repository.GetEnlacesAsync();
        enlaces.Should().BeEquivalentTo(
        [
            new { Nombre = "Leche", Unidad = UnidadReceta.Mililitros, ProductoId = (int?)leche, ContenidoPorUnidad = 1000.5m, SinCoste = false },
            new { Nombre = "Agua", Unidad = UnidadReceta.Mililitros, ProductoId = (int?)null, ContenidoPorUnidad = 0m, SinCoste = true }
        ]);
    }

    [Test]
    public async Task GuardarEnlace_MismoIngredienteEscritoDistinto_CambiaElQueHabia()
    {
        var entera = await CrearProductoAsync("Leche entera");
        var avena = await CrearProductoAsync("Avena");

        await _repository.GuardarEnlaceAsync(Enlace("Azúcar", entera));
        await _repository.GuardarEnlaceAsync(Enlace(" azucar ", avena, 750m));

        var enlaces = await _repository.GetEnlacesAsync();
        enlaces.Should().ContainSingle().Which.Should().Match<EnlaceIngrediente>(
            e => e.ProductoId == avena && e.ContenidoPorUnidad == 750m);
    }

    [Test]
    public async Task GuardarEnlace_MismoNombreConOtraUnidad_SonDosEnlaces()
    {
        var aceite = await CrearProductoAsync("Aceite");

        await _repository.GuardarEnlaceAsync(Enlace("Aceite", aceite, 1000m));
        await _repository.GuardarEnlaceAsync(Enlace("Aceite", aceite, 920m, UnidadReceta.Gramos));

        (await _repository.GetEnlacesAsync()).Should().HaveCount(2);
    }

    [Test]
    public async Task GuardarEnlace_ProductoNoExiste_DevuelveFailure()
    {
        var resultado = await _repository.GuardarEnlaceAsync(Enlace("Leche", 999));

        resultado.Error.Should().BeOfType<EscandalloError.ProductoNoEncontrado>();
        (await _repository.GetEnlacesAsync()).Should().BeEmpty();
    }

    [Test]
    public async Task BorrarElProducto_DejaElEnlaceSinProductoYNoLoMarcaSinCoste()
    {
        var leche = await CrearProductoAsync("Leche entera");
        await _repository.GuardarEnlaceAsync(Enlace("Leche", leche));

        (await _productos.DeleteAsync(leche)).IsSuccess.Should().BeTrue();

        (await _repository.GetEnlacesAsync()).Should().ContainSingle().Which.Should().Match<EnlaceIngrediente>(
            e => e.ProductoId == null && !e.SinCoste);
    }

    [Test]
    public async Task GuardarPrecioVenta_DosVeces_SeQuedaConElUltimo()
    {
        await _repository.GuardarPrecioVentaAsync(new PrecioVentaReceta { RecetaId = 23, Precio = 3.20m });
        await _repository.GuardarPrecioVentaAsync(new PrecioVentaReceta { RecetaId = 23, Precio = 3.50m });

        (await _repository.GetPreciosVentaAsync()).Should().Equal(new PrecioVentaReceta { RecetaId = 23, Precio = 3.50m });
    }
}
