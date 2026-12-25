using Bunit;
using CafeStock.Back.Models;
using CafeStock.Blazor.Components.Shared;
using FluentAssertions;

namespace CafeStock.Tests.Components;

[TestFixture]
public class SelectorDiasSemanaTest
{
    private BunitContext _contexto = null!;
    private DiasSemana? _recibido;

    [SetUp]
    public void SetUp()
    {
        _recibido = null;
        _contexto = new BunitContext();
    }

    [TearDown]
    public void TearDown() => _contexto.Dispose();

    private IRenderedComponent<SelectorDiasSemana> Pintar(DiasSemana valor) =>
        _contexto.Render<SelectorDiasSemana>(p => p
            .Add(c => c.Titulo, "Días de reparto")
            .Add(c => c.Value, valor)
            .Add(c => c.ValueChanged, v => _recibido = v));

    [Test]
    public void Pulsar_UnDiaSinMarcar_LoAnadeSinPerderLosDemas()
    {
        Pintar(DiasSemana.Martes).Find("button[aria-label='Jueves']").Click();

        _recibido.Should().Be(DiasSemana.Martes | DiasSemana.Jueves);
    }

    [Test]
    public void Pulsar_UnDiaMarcado_LoQuitaSinPerderLosDemas()
    {
        Pintar(DiasSemana.Martes | DiasSemana.Jueves).Find("button[aria-label='Martes']").Click();

        _recibido.Should().Be(DiasSemana.Jueves);
    }

    [Test]
    public void SoloLosDiasElegidosSalenMarcados()
    {
        var marcados = Pintar(DiasSemana.Miercoles | DiasSemana.Domingo)
            .FindAll("button[aria-pressed='true']")
            .Select(b => b.GetAttribute("aria-label"));

        marcados.Should().Equal("Miércoles", "Domingo");
    }
}
