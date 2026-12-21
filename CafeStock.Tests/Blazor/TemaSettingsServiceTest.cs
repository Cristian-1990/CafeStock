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
    [TestCase("CAFETAL")]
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

        await servicio.SetAsync(TemaCafeStock.IdCafetal);

        navegador.Guardado.Should().Be(TemaCafeStock.IdCafetal);
        navegador.DataTema.Should().Be(TemaCafeStock.IdCafetal);
        avisado.Should().Be(TemaCafeStock.IdCafetal);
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

    /// <summary>
    /// Los temas que copian en app.css colores de MudBlazor (para no parpadear antes de conectarse Blazor) tienen
    /// que copiarlos bien: cada --mud-palette-x del bloque es igual a la propiedad X de su paleta en TemaCafeStock.
    /// </summary>
    [Test]
    public void AppCss_LosColoresDeMudBlazorCopiadosCoincidenConLaPaleta()
    {
        var css = File.ReadAllText(RutaAppCss());
        var comprobados = 0;

        foreach (var tema in TemaCafeStock.Todos.Skip(1))
        {
            var bloque = Regex.Match(css, $@":root\[data-tema=""{Regex.Escape(tema.Id)}""\]\s*\{{(?<cuerpo>[^}}]*)\}}").Groups["cuerpo"].Value;
            object paleta = tema.Oscuro ? tema.Mud.PaletteDark : tema.Mud.PaletteLight;

            foreach (Match m in Regex.Matches(bloque, @"--mud-palette-(?<nombre>[a-z-]+):\s*(?<valor>[^;]+);"))
            {
                var esperado = ColorDeLaPaleta(paleta, m.Groups["nombre"].Value);
                esperado.Should().NotBeNull($"--mud-palette-{m.Groups["nombre"].Value} del tema {tema.Nombre} no es un color de la paleta");

                var valor = m.Groups["valor"].Value.Trim();
                // Las variables "-rgb" van sin envoltorio ("17,17,17"), como las escribe MudBlazor.
                var copiado = new MudBlazor.Utilities.MudColor(Regex.IsMatch(valor, @"^\d+,\s*\d+,\s*\d+$") ? $"rgb({valor})" : valor);
                (copiado.R, copiado.G, copiado.B, copiado.A).Should().Be((esperado.R, esperado.G, esperado.B, esperado.A),
                    $"--mud-palette-{m.Groups["nombre"].Value} del tema {tema.Nombre} tiene que ser igual que en TemaCafeStock");
                comprobados++;
            }
        }

        comprobados.Should().BePositive();
    }

    /// <summary>
    /// El color que MudBlazor escribe en --mud-palette-{nombre}: una propiedad de la paleta (PrimaryDarken,
    /// ActionDefaultHover, PrimaryContrastText para "primary-text"...), o derivado de una como hace MudBlazor:
    /// "-rgb" es el mismo color y "-hover" el mismo con la opacidad HoverOpacity.
    /// </summary>
    private static MudBlazor.Utilities.MudColor? ColorDeLaPaleta(object paleta, string nombreCss)
    {
        static string Pascal(string css) => string.Concat(css.Split('-').Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
        object? Leer(string propiedad) =>
            (paleta.GetType().GetProperty(propiedad) ?? paleta.GetType().GetProperty(propiedad.Replace("Text", "ContrastText")))
            ?.GetValue(paleta) switch
            {
                MudBlazor.Utilities.MudColor c => c,
                string s => new MudBlazor.Utilities.MudColor(s),
                _ => null
            };

        if (Leer(Pascal(nombreCss)) is MudBlazor.Utilities.MudColor directo) return directo;
        // "-rgb" son solo los tres números, sin transparencia (aunque el color de la paleta la tenga).
        if (nombreCss.EndsWith("-rgb") && Leer(Pascal(nombreCss[..^4])) is MudBlazor.Utilities.MudColor rgb) return rgb.SetAlpha(1.0);
        if (nombreCss.EndsWith("-hover") && Leer(Pascal(nombreCss[..^6])) is MudBlazor.Utilities.MudColor baseHover)
            return baseHover.SetAlpha(((MudBlazor.Palette)paleta).HoverOpacity);
        return null;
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
