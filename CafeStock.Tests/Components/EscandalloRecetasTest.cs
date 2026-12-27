using Bunit;
using Bunit.TestDoubles;
using CafeStock.Back.Auth;
using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Models;
using CafeStock.Back.Services.Escandallos;
using CafeStock.Back.Services.Productos;
using CafeStock.Back.Services.Proveedores;
using CafeStock.Blazor.Components.Pages;
using CafeStock.Blazor.Components.Shared;
using CSharpFunctionalExtensions;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using MudBlazor.Services;

namespace CafeStock.Tests.Components;

[TestFixture]
[SetCulture("es-ES"), SetUICulture("es-ES")]   // la cultura de la app (CulturaApp), no la del equipo
public class EscandalloRecetasTest
{
    private static readonly Producto LecheEntera = new() { Id = 1, Nombre = "Leche entera", Unidad = UnidadMedida.Litros, PrecioUnitario = 1.32m };
    private static readonly Producto Sirope = new() { Id = 3, Nombre = "Sirope", Unidad = UnidadMedida.Bote };

    private BunitContext _contexto = null!;
    private Mock<IEscandalloService> _escandallos = null!;
    private Mock<IProductoService> _productos = null!;
    private BunitAuthorizationContext _sesion = null!;

    [SetUp]
    public void SetUp()
    {
        _contexto = new BunitContext();
        _contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        _contexto.Services.AddMudServices();
        _sesion = _contexto.AddAuthorization();
        _sesion.SetAuthorized("cris");
        _sesion.SetPolicies(Politicas.Encargado);
        _escandallos = new Mock<IEscandalloService>();
        _productos = new Mock<IProductoService>();
        var proveedores = new Mock<IProveedorService>();
        proveedores.Setup(p => p.GetAllAsync()).ReturnsAsync([]);
        _productos.Setup(p => p.GetAllAsync()).ReturnsAsync([LecheEntera, Sirope]);
        _productos.Setup(p => p.ActualizarPrecioUnitarioAsync(It.IsAny<int>(), It.IsAny<decimal>()))
            .ReturnsAsync(Result.Success<Producto, DomainError>(Sirope));
        _escandallos.Setup(s => s.GuardarEnlaceAsync(It.IsAny<EnlaceIngrediente>()))
            .ReturnsAsync((EnlaceIngrediente e) => Result.Success<EnlaceIngrediente, DomainError>(e));
        _escandallos.Setup(s => s.GuardarPrecioVentaAsync(It.IsAny<int>(), It.IsAny<decimal>()))
            .ReturnsAsync((int id, decimal p) => Result.Success<PrecioVentaReceta, DomainError>(new() { RecetaId = id, Precio = p }));
        _contexto.Services.AddSingleton(_escandallos.Object);
        _contexto.Services.AddSingleton(_productos.Object);
        _contexto.Services.AddSingleton(proveedores.Object);
    }

    [TearDown]
    public async Task TearDown() => await _contexto.DisposeAsync();

    /// <summary>Recetas calculadas de verdad: leche a 1,32 € el litro, hielo sin coste y sirope sin precio.</summary>
    private void Hay(params (RecetaRecetario Receta, decimal? Venta)[] recetas)
    {
        var enlaces = new EnlaceIngrediente[]
        {
            new() { Nombre = "Leche", Unidad = UnidadReceta.Mililitros, ProductoId = 1, ContenidoPorUnidad = 1000m },
            new() { Nombre = "Hielos", Unidad = UnidadReceta.Unidades, SinCoste = true },
            new() { Nombre = "Sirope", Unidad = UnidadReceta.Mililitros, ProductoId = 3, ContenidoPorUnidad = 700m }
        }.ToDictionary(e => CalculadoraEscandallo.ClaveDe(e.Nombre, e.Unidad));
        var productos = new[] { LecheEntera, Sirope }.ToDictionary(p => p.Id);
        _escandallos.Setup(s => s.GetAllAsync()).ReturnsAsync(Result.Success<IReadOnlyList<Escandallo>, DomainError>(
            recetas.Select(r => CalculadoraEscandallo.Calcular(r.Receta, enlaces, productos, r.Venta)).ToList()));
    }

    private static RecetaRecetario Receta(int id, string titulo, params IngredienteReceta[] ingredientes) =>
        new(id, titulo, "Cafe", 1, [.. ingredientes]);

    private static readonly IngredienteReceta Leche = new("Leche", 250m, UnidadReceta.Mililitros);   // 0,33 €
    private static readonly IngredienteReceta Hielos = new("Hielos", 4m, UnidadReceta.Unidades);
    private static readonly IngredienteReceta UnSirope = new("Sirope", 20m, UnidadReceta.Mililitros);
    private static readonly IngredienteReceta Canela = new("Canela", 1m, UnidadReceta.Gramos);

    private IRenderedComponent<EscandalloRecetas> Pintar(int? receta = null, GrupoReceta? grupo = null)
    {
        _contexto.Services.GetRequiredService<NavigationManager>().NavigateTo($"escandallo?grupo={grupo}&receta={receta}");
        return _contexto.Render<EscandalloRecetas>();
    }

    private static string Texto(AngleSharp.Dom.IElement e) =>
        string.Join(' ', e.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [Test]
    public void Lista_DiceElCosteYComoVaCadaReceta()
    {
        Hay((Receta(1, "Barata", Leche), 3.30m), (Receta(2, "Cara", Leche), 0.55m),
            (Receta(3, "Sin precio", Leche), null), (Receta(4, "A medias", Leche, Canela), 3.30m));

        Pintar(grupo: GrupoReceta.Bebida).FindAll(".receta").Select(Texto).Should().Equal(
            "Barata 0,33 € Café 11 % de coste",
            "Cara 0,33 € Café Coste alto: 66 %",
            "Sin precio 0,33 € Café Sin precio de venta",
            "A medias — Café Coste incompleto");
    }

    [Test]
    public void Lista_SeparaBebidaDeComida()
    {
        RecetaRecetario De(int id, string titulo, string categoria) => new(id, titulo, categoria, 1, [Leche]);
        Hay((De(1, "Banana bread", "Reposteria"), null), (De(2, "Cheesegg", "Salados"), null), (De(3, "Ice latte", "Cafe"), null),
            (De(4, "Smoothie", "Bebidas"), null), (De(5, "Sopa", "Nueva"), null));

        var pagina = Pintar();
        pagina.FindAll(".grupo-tarjeta").Select(Texto).Should().Equal("Bebida", "Comida", "Otras");
        pagina.FindAll(".receta, .detalle").Should().BeEmpty("de entrada solo salen los iconos y el buscador");

        List<string> Recetas(GrupoReceta grupo)
        {
            _contexto.Services.GetRequiredService<NavigationManager>().NavigateTo($"escandallo?grupo={grupo}");
            return pagina.FindAll(".grupo, .receta-nombre").Select(Texto).ToList();
        }
        Recetas(GrupoReceta.Bebida).Should().Equal("Bebida (2)", "Ice latte", "Smoothie");
        Recetas(GrupoReceta.Comida).Should().Equal("Comida (2)", "Banana bread", "Cheesegg");
        Recetas(GrupoReceta.Otras).Should().Equal("Otras (1)", "Sopa");
        pagina.Find(".grupo-tarjeta[aria-current]").TextContent.Trim().Should().Be("Otras");
    }

    [Test]
    public void Lista_UsaLosSubgruposDelRecetario()
    {
        RecetaRecetario De(string titulo, string categoria, string? subgrupo) => new(titulo.GetHashCode(), titulo, categoria, 1, [Leche], subgrupo);
        Hay((De("Aguacate", "Salados", "Tostadas especiales"), null), (De("Caprese", "Salados", "Rellenos"), null),
            (De("Cheesecake", "Reposteria", "Tartas"), null), (De("Lemon pie", "Reposteria", null), null),
            (De("Ice latte", "Cafe", "Bebidas con café"), null), (De("Smoothie", "Bebidas", "Bebidas sin café"), null));

        Pintar(grupo: GrupoReceta.Comida).FindAll(".subgrupo, .receta-nombre").Select(Texto).Should().Equal(
            "Tartas (1)", "Cheesecake", "Repostería (1)", "Lemon pie", "Rellenos (1)", "Caprese", "Tostadas especiales (1)", "Aguacate");
        Pintar(grupo: GrupoReceta.Bebida).FindAll(".subgrupo").Select(Texto).Should().Equal("Bebidas con café (1)", "Bebidas sin café (1)");
    }

    [Test]
    public void Subgrupos_SalenPlegadosYSeAbrenAlTocarlosAlBuscarOConSuReceta()
    {
        RecetaRecetario De(int id, string titulo, string subgrupo) => new(id, titulo, "Salados", 1, [Leche], subgrupo);
        Hay((De(1, "Caprese", "Rellenos"), null), (De(2, "Aguacate", "Tostadas especiales"), null));
        var navegacion = _contexto.Services.GetRequiredService<NavigationManager>();
        var pagina = Pintar(grupo: GrupoReceta.Comida);
        List<string> Abiertos() => pagina.FindAll(".plegable[open] .subgrupo").Select(Texto).ToList();

        Abiertos().Should().BeEmpty();

        pagina.Find(".plegable summary").Click();
        Abiertos().Should().Equal("Rellenos (1)");
        pagina.Find(".plegable summary").Click();
        Abiertos().Should().BeEmpty();

        pagina.Find(".lista input").Input("agua");
        Abiertos().Should().Equal("Tostadas especiales (1)");
        pagina.Find(".lista input").Input("");
        Abiertos().Should().BeEmpty();

        navegacion.NavigateTo("escandallo?grupo=Comida&receta=2");
        Abiertos().Should().Equal("Tostadas especiales (1)");
        navegacion.NavigateTo("escandallo?grupo=Comida");
        Abiertos().Should().Equal(["Tostadas especiales (1)"], "al volver se sigue donde se estaba");
    }

    [Test]
    public void AbrirUnaRecetaYVolver_SigueEnElMismoGrupo()
    {
        Hay((Receta(7, "Ice latte", Leche), null));

        Pintar(grupo: GrupoReceta.Bebida).Find(".receta").GetAttribute("href").Should().Be("escandallo?grupo=Bebida&receta=7");
        Pintar(7, GrupoReceta.Bebida).Find(".volver").GetAttribute("href").Should().Be("escandallo?grupo=Bebida");
        Pintar(7).Find(".volver").GetAttribute("href").Should().Be("escandallo");
    }

    [Test]
    public void Detalle_ExplicaCadaIngrediente()
    {
        Hay((Receta(1, "Prueba", Leche, Hielos, UnSirope, Canela), 3.30m));

        var pagina = Pintar(1);

        pagina.Find(".foto").GetAttribute("src").Should().Be("escandallo/foto/1");
        pagina.FindAll(".cifras dd").Select(Texto).Should().Equal("—", "€", "—");
        pagina.FindAll(".ingredientes li").Select(Texto).Should().Equal(
            "Leche · 250 ml Leche entera 0,33 € Cambiar",
            "Hielos · 4 ud. No cuenta para el coste Cambiar",
            "Sirope · 20 ml Sirope: no tiene precio Poner precio",
            "Canela · 1 g Sin enlazar Enlazar");
    }

    [Test]
    public void Pendientes_CuentaCadaIngredienteUnaSolaVez()
    {
        Hay((Receta(1, "Una", Canela, UnSirope), null), (Receta(2, "Otra", Canela), null));

        Texto(Pintar().Find(".aviso-pendientes")).Should().StartWith("Quedan 2 ingredientes");
    }

    [Test]
    public void Buscar_IgnoraTildesYMayusculas()
    {
        Hay((Receta(1, "Té frío", Leche), null), (Receta(2, "Smoothie", Leche), null));
        var pagina = Pintar();

        pagina.Find(".lista input").Input("TE FRIO");

        pagina.FindAll(".receta-nombre").Select(Texto).Should().Equal("Té frío");
    }

    [Test]
    public void RecetarioApagado_AvisaYDejaReintentar()
    {
        _escandallos.Setup(s => s.GetAllAsync()).ReturnsAsync(
            Result.Failure<IReadOnlyList<Escandallo>, DomainError>(EscandalloErrors.RecetarioNoDisponible("apagado")));
        var pagina = Pintar();
        pagina.Markup.Should().Contain("Comprueba que el Recetario está encendido");

        Hay((Receta(1, "Ice latte", Leche), null));
        pagina.Find("button").Click();

        pagina.FindAll(".grupo-tarjeta").Select(Texto).Should().Equal("Bebida");
    }

    [Test]
    public void PrecioDeVenta_SeGuardaParaLaRecetaElegida()
    {
        Hay((Receta(7, "Ice latte", Leche), null));
        var pagina = Pintar(7);

        pagina.Find(".cifras input").Change("3,50");

        _escandallos.Verify(s => s.GuardarPrecioVentaAsync(7, 3.50m), Times.Once);
    }

    [Test]
    public void PrecioDeVenta_SiSeBorra_AvisaYVuelveElQueHabia()
    {
        _escandallos.Setup(s => s.GuardarPrecioVentaAsync(7, 0)).ReturnsAsync(
            Result.Failure<PrecioVentaReceta, DomainError>(EscandalloErrors.Validation(["mayor que 0"])));
        Hay((Receta(7, "Ice latte", Leche), 3.30m));
        var pagina = Pintar(7);

        pagina.Find(".cifras input").Change("");

        pagina.WaitForAssertion(() => pagina.Find(".cifras input").GetAttribute("value").Should().Be("3,30"));
        _contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars.Should().ContainSingle(a => a.Severity == Severity.Error);
    }

    [Test]
    public void CambiarDeReceta_NoArrastraElPrecioDeLaAnterior()
    {
        Hay((Receta(1, "Una", Leche), 3.30m), (Receta(2, "Otra", Leche), null));
        var pagina = Pintar(1);
        pagina.Find(".cifras input").GetAttribute("value").Should().Be("3,30");

        _contexto.Services.GetRequiredService<NavigationManager>().NavigateTo("escandallo?receta=2");

        pagina.WaitForAssertion(() => pagina.Find(".cifras input").GetAttribute("value").Should().BeNullOrEmpty());
    }

    // ---- Personal y local ----

    [Test]
    public void Gastos_QuienNoEsAdmin_NiLosVeNiSeCargan()
    {
        Hay((Receta(1, "Ice latte", Leche) with { MinutosElaboracion = 3 }, 3.30m));

        var pagina = Pintar(1, GrupoReceta.Bebida);

        pagina.FindAll(".gastos").Should().BeEmpty();
        Cifras(pagina.Find(".detalle")).Should().Equal("0,33 €", "€", "2,67 €");
        Texto(pagina.Find(".receta-coste")).Should().Be("0,33 €");
        pagina.Markup.Should().NotContain("Trabajador");
        _escandallos.Verify(s => s.GetGastosAsync(), Times.Never);
    }

    private AngleSharp.Dom.IElement Gastos(RecetaRecetario receta, decimal? venta, decimal local = 6m)
    {
        _sesion.SetPolicies(Politicas.Encargado, Politicas.Admin);
        _escandallos.Setup(s => s.GetGastosAsync()).ReturnsAsync(new GastosMensuales { CosteHora = 18m, CosteHoraLocal = local });
        Hay((receta, venta));
        return Pintar(receta.Id).Find(".detalle");
    }

    private static IEnumerable<string> Importes(AngleSharp.Dom.IElement gastos) => gastos.QuerySelectorAll(".gastos dd").Select(Texto);
    private static IEnumerable<string> Cifras(AngleSharp.Dom.IElement detalle) => detalle.QuerySelectorAll(".cifras dd").Select(Texto);

    [Test]
    public void Gastos_ElAdmin_LosVePlegadosYCalculadosSolos()
    {
        var gastos = Gastos(Receta(1, "Ice latte", Leche) with { MinutosElaboracion = 3 }, 3.30m);

        Cifras(gastos).Should().Equal(["1,23 €", "€", "1,77 €"], "cuesta los ingredientes (0,33 €) y hacerla (0,90 €)");
        Texto(gastos.QuerySelector(".desglose")!).Should().Be("Ingredientes: 0,33 €. Trabajador: 0,90 € (3 min para 1 ración).");
        Texto(gastos).Should().Contain("11 % de coste", "sigue siendo solo de ingredientes");

        gastos.QuerySelector(".gastos")!.HasAttribute("open").Should().BeFalse();
        Importes(gastos).Should().Equal("100 %", "3,00 €", "11 %", "0,33 €", "30 %", "0,90 €", "10 %", "0,30 €", "49 %", "1,47 €");
        Texto(gastos).Should().NotContain("Falta");
        gastos.QuerySelectorAll(".gastos button").Should().BeEmpty("los gastos no se ponen en cada receta");
    }

    [Test]
    public void Gastos_SinPrecioDeVenta_CuestaIncluyeHacerlaYDicenQueFalta()
    {
        var gastos = Gastos(Receta(1, "Carrot cake", Leche) with { Raciones = 12, MinutosElaboracion = 20 }, null);

        Cifras(gastos).First().Should().Be("0,53 €", "0,0275 € de leche y 0,50 € de hacerla");
        Importes(gastos).Should().Equal("", "—", "", "0,03 €", "", "0,50 €", "", "0,17 €", "", "—");
        Texto(gastos).Should().Contain("Trabajador: 0,50 € (20 min para 12 raciones).").And.Contain("Falta: el precio de venta.");
    }

    [Test]
    public void Gastos_SinMinutos_DicenQueFalta()
    {
        var gastos = Gastos(Receta(1, "Ice latte", Leche), 3.30m);

        Cifras(gastos).First().Should().Be("0,33 €");
        Texto(gastos.QuerySelector(".desglose")!).Should().Be("En «Cuesta» solo cuentan los ingredientes.");
        Importes(gastos).Should().Equal("100 %", "3,00 €", "11 %", "0,33 €", "", "—", "", "—", "", "—");
        Texto(gastos).Should().Contain("Falta: los minutos de elaboración, en el Recetario.");
    }

    [Test]
    public void Gastos_SinPrecioDelLocal_LoPiden()
    {
        var gastos = Gastos(Receta(1, "Ice latte", Leche) with { MinutosElaboracion = 3 }, 3.30m, local: 0m);

        Texto(gastos).Should().Contain("Falta: el precio de una hora de local, en los gastos de la primera página.");
    }

    [Test]
    public void GastosGenerales_SoloEnLaPrimeraPaginaYSoloParaElAdmin()
    {
        Hay((Receta(1, "Ice latte", Leche), 3.30m));
        Pintar().FindComponents<GastosGenerales>().Should().BeEmpty();

        _sesion.SetPolicies(Politicas.Encargado, Politicas.Admin);
        Pintar().FindComponents<GastosGenerales>().Should().ContainSingle();
        Pintar(1).FindComponents<GastosGenerales>().Should().BeEmpty();
    }

    [Test]
    public async Task GastosGenerales_GuardaLosDeTodasLasRecetas()
    {
        _escandallos.Setup(s => s.GuardarGastosAsync(It.IsAny<GastosMensuales>()))
            .ReturnsAsync((GastosMensuales g) => Result.Success<GastosMensuales, DomainError>(g));
        _contexto.Render<MudPopoverProvider>();
        var vista = _contexto.Render<MudDialogProvider>();
        GastosMensuales? puestos = null;
        var boton = _contexto.Render<GastosGenerales>(p => p.Bind(g => g.Gastos, puestos, g => puestos = g)).Find("button");
        var abierta = boton.ClickAsync(new());
        Guardar(vista).HasAttribute("disabled").Should().BeTrue();

        vista.FindAll("input")[0].Input("18");
        Guardar(vista).HasAttribute("disabled").Should().BeTrue("falta el local");
        vista.FindAll("input")[1].Input("6");
        Texto(vista.Find(".ejemplo")).Should().Be("Ejemplo: 10 minutos de trabajo cuestan 3,00 €.");
        Guardar(vista).Click();
        await abierta;

        var esperados = new GastosMensuales { CosteHora = 18m, CosteHoraLocal = 6m };
        _escandallos.Verify(s => s.GuardarGastosAsync(esperados), Times.Once);
        puestos.Should().Be(esperados, "la página los usa sin recargar");
    }

    // ---- Diálogo ----

    private async Task<(IRenderedComponent<MudDialogProvider> Vista, IDialogReference Dialogo)> AbrirAsync(
        IngredienteReceta ingrediente, EnlaceIngrediente? enlace = null)
    {
        _contexto.Render<MudPopoverProvider>();
        var vista = _contexto.Render<MudDialogProvider>();
        IDialogReference dialogo = null!;
        await vista.InvokeAsync(async () => dialogo = await _contexto.Services.GetRequiredService<IDialogService>()
            .ShowAsync<EnlazarIngredienteDialog>("Enlazar", new DialogParameters<EnlazarIngredienteDialog>
            {
                { d => d.Ingrediente, ingrediente },
                { d => d.Enlace, enlace },
                { d => d.Productos, [LecheEntera, Sirope] }
            }));
        return (vista, dialogo);
    }

    private static AngleSharp.Dom.IElement Guardar(IRenderedComponent<MudDialogProvider> vista) =>
        vista.FindAll("button").Single(b => Texto(b) == "Guardar");

    private static async Task<EnlazarIngredienteDialog.Resultado> ResultadoAsync(IDialogReference dialogo) =>
        (EnlazarIngredienteDialog.Resultado)(await dialogo.Result)!.Data!;

    [Test]
    public async Task Dialogo_ElegirUnProductoPorLitros_ProponeMilMililitrosYEnseñaLoQueCuesta()
    {
        var (vista, dialogo) = await AbrirAsync(Leche);
        Guardar(vista).HasAttribute("disabled").Should().BeTrue();

        await vista.InvokeAsync(() => vista.FindComponent<MudAutocomplete<Producto>>().Instance.ValueChanged.InvokeAsync(LecheEntera));

        vista.Markup.Should().NotContain("Si es café");
        Texto(vista.Find("[aria-live=polite]")).Should().Be("Así, 250 ml cuestan 0,33 €.");
        Guardar(vista).Click();
        (await ResultadoAsync(dialogo)).Should().Be(new EnlazarIngredienteDialog.Resultado(
            new EnlaceIngrediente { Nombre = "Leche", Unidad = UnidadReceta.Mililitros, ProductoId = 1, ContenidoPorUnidad = 1000m }, null));
    }

    [Test]
    public async Task Dialogo_ProductoSinPrecio_LoPideYLoDevuelve()
    {
        var (vista, dialogo) = await AbrirAsync(UnSirope,
            new EnlaceIngrediente { Nombre = "Sirope", Unidad = UnidadReceta.Mililitros, ProductoId = 3, ContenidoPorUnidad = 700m });
        Guardar(vista).HasAttribute("disabled").Should().BeTrue();

        await vista.InvokeAsync(() => vista.FindComponents<MudNumericField<decimal?>>()[0].Instance.ValueChanged.InvokeAsync(8.40m));
        vista.Markup.Should().Contain("Si es café");
        Guardar(vista).Click();

        var resultado = await ResultadoAsync(dialogo);
        resultado.PrecioNuevo.Should().Be(8.40m);
        resultado.Enlace.ProductoId.Should().Be(3);
        resultado.Enlace.ContenidoPorUnidad.Should().Be(700m);
    }

    [Test]
    public async Task Dialogo_NoCuenta_DevuelveElEnlaceSinProducto()
    {
        var (vista, dialogo) = await AbrirAsync(Hielos,
            new EnlaceIngrediente { Nombre = "Hielos", Unidad = UnidadReceta.Unidades, SinCoste = true });

        Guardar(vista).Click();

        (await ResultadoAsync(dialogo)).Should().Be(new EnlazarIngredienteDialog.Resultado(
            new EnlaceIngrediente { Nombre = "Hielos", Unidad = UnidadReceta.Unidades, SinCoste = true }, null));
    }

    [Test]
    public async Task Dialogo_SiElNombreDiceElPeso_LoPoneSolo()
    {
        var harina = new Producto { Id = 9, Nombre = "Harina de trigo Gallo 2,5 Kg", Unidad = UnidadMedida.Gramos, PrecioUnitario = 2.90m };
        var (vista, _) = await AbrirAsync(new IngredienteReceta("Harina", 220m, UnidadReceta.Gramos));

        await vista.InvokeAsync(() => vista.FindComponent<MudAutocomplete<Producto>>().Instance.ValueChanged.InvokeAsync(harina));

        vista.Markup.Should().Contain("Peso del producto");
        Texto(vista.Find("[aria-live=polite]")).Should().Be("Así, 220 g cuestan 0,26 €.");
    }

    [TestCase("Harina de trigo Gallo 2,5 Kg", UnidadReceta.Gramos, 2500)]
    [TestCase("Burundi Butegana — 250g", UnidadReceta.Gramos, 250)]
    [TestCase("Agua Bezoya 50 cl", UnidadReceta.Mililitros, 500)]
    [TestCase("Zumo 1.5 L", UnidadReceta.Mililitros, 1500)]
    [TestCase("Burundi Butegana — 1kg", UnidadReceta.Mililitros, null)]   // de un kilo de café no salen 1000 ml
    [TestCase("Néctar 6 x 200 ml", UnidadReceta.Mililitros, null)]
    [TestCase("Chocolate valor 70%", UnidadReceta.Gramos, null)]
    [TestCase("Tónica 7 gotas", UnidadReceta.Gramos, null)]
    [TestCase("Azúcar moreno", UnidadReceta.Gramos, null)]
    public void TamañoEnNombre_SoloLoQueSeguroDice(string nombre, UnidadReceta unidad, int? esperado) =>
        CafeStock.Blazor.Services.TextosEscandallo.TamañoEnNombre(nombre, unidad).Should().Be(esperado);

    [TestCase(0, "0,00 €")]
    [TestCase(0.004, "< 0,01 €")]
    [TestCase(1.5, "1,50 €")]
    public void Euros_NoEscondeLoQueNoLlegaAUnCentimo(decimal importe, string esperado) =>
        CafeStock.Blazor.Services.TextosEscandallo.Euros(importe).Should().Be(esperado);
}
