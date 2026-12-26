using Bunit;
using CafeStock.Blazor.Components.Shared;
using FluentAssertions;
using MudBlazor.Services;

namespace CafeStock.Tests.Components;

[TestFixture]
public class ContadorCantidadTest
{
    // MudBlazor registra servicios que solo se pueden liberar de forma asíncrona: de ahí el DisposeAsync.
    private BunitContext _contexto = null!;
    private decimal? _recibido;

    [SetUp]
    public void SetUp()
    {
        _recibido = null;
        _contexto = new BunitContext();
        _contexto.Services.AddMudServices();
        _contexto.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [TearDown]
    public async Task TearDown() => await _contexto.DisposeAsync();

    private IRenderedComponent<ContadorCantidad> Pintar(decimal valor) =>
        _contexto.Render<ContadorCantidad>(p => p
            .Add(c => c.Nombre, "Leche")
            .Add(c => c.Value, valor)
            .Add(c => c.ValueChanged, v => _recibido = v));

    [TestCase(2, 3)]
    [TestCase(0.5, 1.5)]
    public void Sumar_AvisaConUnoMas(decimal valor, decimal esperado)
    {
        Pintar(valor).Find("button[aria-label='Sumar 1 a Leche']").Click();

        _recibido.Should().Be(esperado);
    }

    [TestCase(2, 1)]
    [TestCase(0.5, 0)]   // medio paquete: se queda en 0, no en -0,5
    [TestCase(0, 0)]
    public void Restar_AvisaConUnoMenosSinBajarDeCero(decimal valor, decimal esperado)
    {
        Pintar(valor).Find("button[aria-label='Restar 1 a Leche']").Click();

        _recibido.Should().Be(esperado);
    }

    [Test]
    [SetCulture("es-ES"), SetUICulture("es-ES")]   // la cultura de la app (CulturaApp), no la del equipo
    public void Escribir_UnDecimalConComa_AvisaConEseValor()
    {
        Pintar(2).Find("input").Change("1,5");

        _recibido.Should().Be(1.5m);
    }
}
