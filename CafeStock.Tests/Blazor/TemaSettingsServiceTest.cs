using System.Text.RegularExpressions;
using CafeStock.Blazor.Services;
using FluentAssertions;
using Microsoft.JSInterop;

namespace CafeStock.Tests.Blazor;

/// <summary>Tema visual guardado en el navegador: qué tema se pone y que cada tema tenga sus estilos.</summary>
[TestFixture]
public class TemaSettingsServiceTest
{
    /// <summary>localStorage y &lt;html data-tema&gt; de mentira: guarda lo que la app escribiría en el navegador.</summary>
    private sealed class NavegadorFalso(string? guardado) : IJSRuntime
    {
        public string? Guardado { get; private set; } = guardado;
        public string? DataTema { get; private set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            switch (identifier)
            {
                case "localStorage.getItem": return ValueTask.FromResult((TValue)(object?)Guardado!);
                case "localStorage.setItem": Guardado = (string?)args![1]; break;
                case "document.documentElement.setAttribute": DataTema = (string?)args![1]; break;
            }
            return ValueTask.FromResult(default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("tema-que-ya-no-existe")]
    [TestCase("BLANCONEGRO")]
    public async Task InitializeAsync_TemaGuardadoQueNoExiste_PoneCafe(string? guardado)
    {
        var servicio = new TemaSettingsService(new NavegadorFalso(guardado));

        await servicio.InitializeAsync();

        servicio.Actual.Should().Be(TemaCafeStock.IdCafe);
        servicio.Tema.Mud.Should().BeSameAs(TemaCafeStock.Tema);
    }

    [Test]
    public async Task InitializeAsync_ConservaElTemaQueYaTeniaElegido()
    {
        foreach (var tema in TemaCafeStock.Todos)
        {
            var servicio = new TemaSettingsService(new NavegadorFalso(tema.Id));

            await servicio.InitializeAsync();

            servicio.Actual.Should().Be(tema.Id);
        }
    }

    [Test]
    public async Task SetAsync_GuardaElTemaLoAplicaYAvisa()
    {
        var navegador = new NavegadorFalso(null);
        var servicio = new TemaSettingsService(navegador);
        string? avisado = null;
        servicio.TemaCambiado += id => avisado = id;

        await servicio.SetAsync(TemaCafeStock.IdBlancoNegro);

        navegador.Guardado.Should().Be(TemaCafeStock.IdBlancoNegro);
        navegador.DataTema.Should().Be(TemaCafeStock.IdBlancoNegro);
        avisado.Should().Be(TemaCafeStock.IdBlancoNegro);
    }

    [Test]
    public async Task SetAsync_IdDesconocido_GuardaCafe()
    {
        var navegador = new NavegadorFalso(TemaCafeStock.IdBlancoNegro);
        var servicio = new TemaSettingsService(navegador);

        await servicio.SetAsync("<script>");

        servicio.Actual.Should().Be(TemaCafeStock.IdCafe);
        navegador.Guardado.Should().Be(TemaCafeStock.IdCafe);
    }

    [Test]
    public void Todos_IdsUnicosYCafePrimero()
    {
        TemaCafeStock.Todos[0].Id.Should().Be(TemaCafeStock.IdCafe);
        TemaCafeStock.Todos.Select(t => t.Id).Should().OnlyHaveUniqueItems();
        TemaCafeStock.Todos.Should().AllSatisfy(t => t.Muestra.Should().HaveCount(3));
    }

    /// <summary>
    /// Café son las variables de <c>:root</c>; cada uno de los demás necesita su bloque <c>:root[data-tema="..."]</c>
    /// en app.css. Sin él, el tema se podría elegir pero se vería igual que Café.
    /// </summary>
    [Test]
    public void AppCss_TieneUnBloquePorCadaTema()
    {
        var css = File.ReadAllText(RutaAppCss());

        foreach (var tema in TemaCafeStock.Todos.Skip(1))
            css.Should().MatchRegex($@":root\[data-tema=""{Regex.Escape(tema.Id)}""\]\s*\{{", $"el tema {tema.Nombre} necesita sus variables");
    }

    private static string RutaAppCss()
    {
        for (var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); dir is not null; dir = dir.Parent)
        {
            var ruta = Path.Combine(dir.FullName, "CafeStock.Blazor", "wwwroot", "app.css");
            if (File.Exists(ruta)) return ruta;
        }
        throw new FileNotFoundException("No se encuentra CafeStock.Blazor/wwwroot/app.css");
    }
}
