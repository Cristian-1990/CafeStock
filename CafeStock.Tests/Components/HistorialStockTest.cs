using Bunit;
using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.MovimientosStock;
using CafeStock.Back.Errors.Productos;
using CafeStock.Back.Models;
using CafeStock.Back.Services.MovimientosStock;
using CafeStock.Back.Services.Productos;
using CafeStock.Blazor.Components.Pages;
using CSharpFunctionalExtensions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Services;

namespace CafeStock.Tests.Components;

[TestFixture]
public class HistorialStockTest
{
    private BunitContext _contexto = null!;
    private Mock<IProductoService> _productos = null!;
    private Mock<IMovimientoStockService> _movimientos = null!;

    [SetUp]
    public void SetUp()
    {
        _contexto = new BunitContext();
        _contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        _contexto.Services.AddMudServices();
        _productos = new Mock<IProductoService>();
        _movimientos = new Mock<IMovimientoStockService>();
        _contexto.Services.AddSingleton(_productos.Object);
        _contexto.Services.AddSingleton(_movimientos.Object);
        _productos.Setup(s => s.GetByIdAsync(7)).ReturnsAsync(Result.Success<Producto, DomainError>(
            new Producto { Id = 7, Nombre = "Leche", StockActual = 11 }));
    }

    // Asíncrono: los servicios de MudBlazor solo se pueden cerrar así.
    [TearDown]
    public async Task TearDown() => await _contexto.DisposeAsync();

    private void Hay(params MovimientoStock[] movimientos) =>
        _movimientos.Setup(s => s.GetPorProductoAsync(7, It.IsAny<int>())).ReturnsAsync((int _, int cantidad) =>
            Result.Success<IReadOnlyList<MovimientoStock>, DomainError>(movimientos.Take(cantidad).ToList()));

    private IRenderedComponent<HistorialStock> Pintar(int id = 7) =>
        _contexto.Render<HistorialStock>(p => p.Add(c => c.Id, id));

    private static List<string[]> Filas(IRenderedComponent<HistorialStock> pagina) =>
        pagina.FindAll("tbody tr").Select(f => f.QuerySelectorAll("td").Select(c => c.TextContent.Trim()).ToArray()).ToList();

    [Test]
    public void CadaMovimiento_DiceQuePasoCuantoCambioCuantoQuedaYQuien()
    {
        var fecha = new DateTime(2026, 12, 26, 14, 10, 0);
        Hay(new() { Fecha = fecha, Tipo = TipoMovimientoStock.Recuento, Cantidad = -1, StockResultante = 11, Usuario = "Marta" },
            new() { Fecha = fecha, Tipo = TipoMovimientoStock.Recepcion, Cantidad = 2, StockResultante = 12, Usuario = "Luis" },
            new() { Fecha = fecha, Tipo = TipoMovimientoStock.Recuento, Cantidad = 0, StockResultante = 10, Usuario = "Luis" },
            new() { Fecha = fecha, Tipo = TipoMovimientoStock.Inicial, Cantidad = 10, StockResultante = 10 });

        var filas = Filas(Pintar());

        filas.Should().HaveCount(4);
        filas[0][1..].Should().Equal("Recuento", "−1", "11", "Marta");
        filas[1][1..].Should().Equal("Recepción", "+2", "12", "Luis");
        filas[2][1..].Should().Equal("Recuento", "0", "10", "Luis");
        filas[3][1..].Should().Equal("Punto de partida", "+10", "10", "—");
    }

    [Test]
    public void TodosLosTipos_TienenTextoEnEspanol()
    {
        var tipos = Enum.GetValues<TipoMovimientoStock>();
        Hay(tipos.Select(t => new MovimientoStock { Tipo = t }).ToArray());

        var textos = Filas(Pintar()).Select(f => f[1]).ToList();

        textos.Should().OnlyHaveUniqueItems().And.HaveCount(tipos.Length);
        // Un tipo nuevo sin traducir saldría con su nombre del código. "Recuento" se escribe igual.
        textos.Should().NotIntersectWith(tipos.Where(t => t != TipoMovimientoStock.Recuento).Select(t => t.ToString()));
    }

    [Test]
    public void ConMasDe50_EnsenaLosUltimosYElBotonTraeElResto()
    {
        Hay(Enumerable.Range(1, 60).Select(i => new MovimientoStock { Id = i }).ToArray());
        var pagina = Pintar();
        Filas(pagina).Should().HaveCount(50);

        pagina.FindAll("button").Single(b => b.TextContent.Contains("Ver más antiguos")).Click();

        Filas(pagina).Should().HaveCount(60);
        pagina.Markup.Should().NotContain("Ver más antiguos");
    }

    [Test]
    public void ProductoQueNoExiste_LoDice()
    {
        _productos.Setup(s => s.GetByIdAsync(99)).ReturnsAsync(Result.Failure<Producto, DomainError>(ProductoErrors.NotFound(99)));

        Pintar(99).Markup.Should().Contain("No se ha encontrado este producto");
    }

    [Test]
    public void SiFallaLaLectura_LoDiceSinDetallesTecnicos()
    {
        _movimientos.Setup(s => s.GetPorProductoAsync(7, It.IsAny<int>())).ReturnsAsync(
            Result.Failure<IReadOnlyList<MovimientoStock>, DomainError>(MovimientoStockErrors.DatabaseError("disk I/O error")));

        var pagina = Pintar();

        pagina.Markup.Should().Contain("No se ha podido cargar el historial").And.NotContain("disk I/O");
    }
}
