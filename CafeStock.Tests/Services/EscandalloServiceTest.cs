using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Escandallos.Base;
using CafeStock.Back.Services.Escandallos;
using CafeStock.Back.Services.Productos;
using CafeStock.Back.Validators.Escandallos;
using CSharpFunctionalExtensions;
using FluentAssertions;
using Moq;

namespace CafeStock.Tests.Services;

[TestFixture]
public class EscandalloServiceTest
{
    private Mock<IRecetarioClient> _recetario;
    private Mock<IEscandalloRepository> _repository;
    private Mock<IProductoService> _productos;
    private EscandalloService _service;

    [SetUp]
    public void Setup()
    {
        _recetario = new Mock<IRecetarioClient>();
        _repository = new Mock<IEscandalloRepository>();
        _productos = new Mock<IProductoService>();
        _service = new EscandalloService(_recetario.Object, _repository.Object, _productos.Object, new ValidadorEnlaceIngrediente());

        Productos(new Producto { Id = 1, Nombre = "Leche entera", PrecioUnitario = 1.32m },
            new Producto { Id = 2, Nombre = "Café 1 kg", PrecioUnitario = 24m },
            new Producto { Id = 3, Nombre = "Sirope", PrecioUnitario = 0m });
        Enlaces(new EnlaceIngrediente { Nombre = "Leche", Unidad = UnidadReceta.Mililitros, ProductoId = 1, ContenidoPorUnidad = 1000m },
            new EnlaceIngrediente { Nombre = "Café", Unidad = UnidadReceta.Gramos, ProductoId = 2, ContenidoPorUnidad = 1000m },
            new EnlaceIngrediente { Nombre = "Sirope", Unidad = UnidadReceta.Mililitros, ProductoId = 3, ContenidoPorUnidad = 700m },
            new EnlaceIngrediente { Nombre = "Hielos", Unidad = UnidadReceta.Unidades, SinCoste = true });
        Precios();
    }

    private void Productos(params Producto[] productos) => _productos.Setup(p => p.GetAllAsync()).ReturnsAsync(productos);
    private void Enlaces(params EnlaceIngrediente[] enlaces) => _repository.Setup(r => r.GetEnlacesAsync()).ReturnsAsync(enlaces);
    private void Precios(params PrecioVentaReceta[] precios) => _repository.Setup(r => r.GetPreciosVentaAsync()).ReturnsAsync(precios);
    private void Recetas(params RecetaRecetario[] recetas) => _recetario.Setup(r => r.GetRecetasAsync())
        .ReturnsAsync(Result.Success<IReadOnlyList<RecetaRecetario>, DomainError>(recetas));

    private static readonly IngredienteReceta Leche = new("Leche", 250m, UnidadReceta.Mililitros);   // 0,33 €
    private static readonly IngredienteReceta Cafe = new("Café", 18m, UnidadReceta.Gramos);          // 0,432 €
    private static readonly IngredienteReceta Hielos = new("Hielos", 4m, UnidadReceta.Unidades);

    private static RecetaRecetario Receta(int raciones, params IngredienteReceta[] ingredientes) =>
        new(23, "Ice latte", "Cafe", raciones, [.. ingredientes]);

    private async Task<Escandallo> CalcularAsync(RecetaRecetario receta)
    {
        Recetas(receta);
        return (await _service.GetAllAsync()).Value.Single();
    }

    [Test]
    public async Task TodoEnlazado_CalculaCostePorcentajeYMargen()
    {
        Precios(new PrecioVentaReceta { RecetaId = 23, Precio = 3.30m }); // 3 € sin IVA

        var escandallo = await CalcularAsync(Receta(1, Leche, Cafe, Hielos));

        escandallo.CosteRacion.Should().Be(0.762m);
        escandallo.PrecioVenta.Should().Be(3.30m);
        escandallo.PorcentajeCoste.Should().BeApproximately(25.4m, 0.0001m);
        escandallo.Margen.Should().BeApproximately(2.238m, 0.0001m);
        escandallo.Lineas.Select(l => l.Estado).Should().Equal(
            EstadoLineaEscandallo.Calculada, EstadoLineaEscandallo.Calculada, EstadoLineaEscandallo.SinCoste);
    }

    // 12,50 € la hora, y de media el 40 % de lo que se cobra se va en personal
    private static readonly GastosMensuales Gastos = new() { Personal = 4000m, HorasPagadas = 320m, Ventas = 10000m };

    private async Task<(Escandallo Escandallo, RepartoGastos Reparto)> RepartirAsync(int? minutos, GastosMensuales? gastos = null)
    {
        Precios(new PrecioVentaReceta { RecetaId = 23, Precio = 3.30m }); // 3 € sin IVA: la media de personal son 1,20 €
        var escandallo = await CalcularAsync(Receta(1, Leche, Cafe, Hielos) with { MinutosElaboracion = minutos });
        return (escandallo, CalculadoraEscandallo.Repartir(escandallo, gastos ?? Gastos));
    }

    [Test]
    public async Task RepartirGastos_CadaEuroSaleUnaSolaVez()
    {
        var (escandallo, reparto) = await RepartirAsync(minutos: 3);

        reparto.Hacerla.Should().BeApproximately(0.625m, 0.0001m);
        reparto.RestoPersonal.Should().BeApproximately(1.2m - 0.625m, 0.0001m);
        reparto.Local.Should().BeApproximately(0.9m, 0.0001m, "de entrada es el 30 %");
        (escandallo.CosteRacion + reparto.Hacerla + reparto.RestoPersonal + reparto.Local + reparto.Queda)
            .Should().BeApproximately(3m, 0.0001m, "todo suma lo que se cobra sin IVA");
        escandallo.PorcentajeCoste.Should().BeApproximately(25.4m, 0.0001m, "el % de coste es solo de ingredientes");
    }

    [Test]
    public async Task RepartirGastos_QuedaSoloBajaSiHacerlaSuperaLaMedia()
    {
        var sinMinutos = (await RepartirAsync(minutos: null)).Reparto;
        var pocoTrabajo = (await RepartirAsync(minutos: 3)).Reparto;
        var muchoTrabajo = (await RepartirAsync(minutos: 12)).Reparto;   // 2,50 €, 1,30 € más que la media

        sinMinutos.Hacerla.Should().BeNull();
        sinMinutos.RestoPersonal.Should().BeApproximately(1.2m, 0.0001m);
        pocoTrabajo.Queda.Should().BeApproximately(sinMinutos.Queda!.Value, 0.0001m);
        muchoTrabajo.RestoPersonal.Should().Be(0m);
        muchoTrabajo.Queda.Should().BeApproximately(sinMinutos.Queda!.Value - 1.3m, 0.0001m);
    }

    [Test]
    public async Task RepartirGastos_SinVentasDelMes_NoInventaElResto()
    {
        var reparto = (await RepartirAsync(3, Gastos with { Ventas = 0 })).Reparto;

        reparto.Hacerla.Should().NotBeNull();
        reparto.RestoPersonal.Should().BeNull();
        reparto.Queda.Should().BeNull();
    }

    [TestCase(20, 12, 4000, 320, 0.3472, TestName = "20 min para 12 raciones")]
    [TestCase(40, 12, 4000, 320, 0.6944, TestName = "El doble de tiempo cuesta el doble")]
    [TestCase(null, 12, 4000, 320, null, TestName = "Sin minutos")]
    [TestCase(0, 12, 4000, 320, null, TestName = "Con 0 minutos")]
    [TestCase(20, 0, 4000, 320, null, TestName = "Sin raciones")]
    [TestCase(20, 12, 4000, null, null, TestName = "Sin horas")]
    [TestCase(20, 12, 0, 320, null, TestName = "Sin personal")]
    public async Task RepartirGastos_HacerlaSinPrecioDeVenta(int? minutos, int raciones, int personal, int? horas, double? esperado)
    {
        var escandallo = await CalcularAsync(Receta(raciones, Leche) with { MinutosElaboracion = minutos });

        var reparto = CalculadoraEscandallo.Repartir(escandallo, new GastosMensuales { Personal = personal, HorasPagadas = horas, Ventas = 10000m });

        if (esperado is { } e) reparto.Hacerla.Should().BeApproximately((decimal)e, 0.0001m);
        else reparto.Hacerla.Should().BeNull("0 € parecería un dato bueno");
        reparto.Local.Should().BeNull("sin precio de venta no hay porcentaje que aplicar");
        reparto.Queda.Should().BeNull();
    }

    [TestCase(0, 320, 30, 100)]
    [TestCase(4000, 0, 30, 100)]
    [TestCase(4000, null, 30, 100)]
    [TestCase(4000, 320, -1, 100)]
    [TestCase(4000, 320, 101, 100)]
    [TestCase(4000, 320, 30, 0)]
    public async Task GuardarGastos_NoValidos_NoLleganALaBase(int personal, int? horas, int local, int ventas)
    {
        var resultado = await _service.GuardarGastosAsync(
            new GastosMensuales { Personal = personal, HorasPagadas = horas, PorcentajeLocal = local, Ventas = ventas });

        resultado.Error.Should().BeOfType<EscandalloError.Validation>();
        _repository.Verify(r => r.GuardarGastosAsync(It.IsAny<GastosMensuales>()), Times.Never);
    }

    [Test]
    public async Task VariasRaciones_ElCosteEsPorRacion()
    {
        (await CalcularAsync(Receta(4, Leche, Cafe))).CosteRacion.Should().Be(0.1905m);
    }

    [Test]
    public async Task IngredienteEscritoSinTildeNiMayusculas_SeEnlazaIgual()
    {
        (await CalcularAsync(Receta(1, Cafe with { Nombre = "CAFE" }))).CosteRacion.Should().Be(0.432m);
    }

    [TestCase("Matcha", UnidadReceta.Gramos, EstadoLineaEscandallo.SinEnlazar)]
    [TestCase("Leche", UnidadReceta.Gramos, EstadoLineaEscandallo.SinEnlazar, TestName = "Mismo nombre con otra unidad")]
    [TestCase("Sirope", UnidadReceta.Mililitros, EstadoLineaEscandallo.ProductoSinPrecio)]
    public async Task FaltaUnDato_ElCosteQuedaIncompletoYNoSumaAMedias(string nombre, UnidadReceta unidad, EstadoLineaEscandallo estado)
    {
        Precios(new PrecioVentaReceta { RecetaId = 23, Precio = 3.30m });

        var escandallo = await CalcularAsync(Receta(1, Leche, new IngredienteReceta(nombre, 2m, unidad)));

        escandallo.Lineas[1].Estado.Should().Be(estado);
        escandallo.Completo.Should().BeFalse();
        escandallo.CosteRacion.Should().BeNull();
        escandallo.PorcentajeCoste.Should().BeNull();
        escandallo.Margen.Should().BeNull();
    }

    [Test]
    public async Task ProductoBorradoDespuesDeEnlazar_QuedaSinEnlazarYNoAGratis()
    {
        Enlaces(new EnlaceIngrediente { Nombre = "Leche", Unidad = UnidadReceta.Mililitros, ProductoId = null, ContenidoPorUnidad = 1000m });

        (await CalcularAsync(Receta(1, Leche))).Lineas.Single().Estado.Should().Be(EstadoLineaEscandallo.SinEnlazar);
    }

    [Test]
    public async Task SinIngredientesOSinRaciones_NoDaCosteCero()
    {
        (await CalcularAsync(Receta(1))).CosteRacion.Should().BeNull();
        (await CalcularAsync(Receta(0, Leche))).CosteRacion.Should().BeNull();
    }

    [Test]
    public async Task SinPrecioDeVenta_DaElCosteSinPorcentaje()
    {
        var escandallo = await CalcularAsync(Receta(1, Leche));

        escandallo.CosteRacion.Should().Be(0.33m);
        escandallo.PorcentajeCoste.Should().BeNull();
        escandallo.Margen.Should().BeNull();
    }

    [Test]
    public async Task VariasRecetas_SalenPorOrdenAlfabetico()
    {
        Recetas(Receta(1, Leche) with { Id = 1, Titulo = "Smoothie" }, Receta(1, Leche) with { Id = 2, Titulo = "Ándalus" });

        (await _service.GetAllAsync()).Value.Select(e => e.Receta.Titulo).Should().Equal("Ándalus", "Smoothie");
    }

    [Test]
    public async Task RecetarioApagado_DevuelveSuError()
    {
        _recetario.Setup(r => r.GetRecetasAsync()).ReturnsAsync(
            Result.Failure<IReadOnlyList<RecetaRecetario>, DomainError>(EscandalloErrors.RecetarioNoDisponible("apagado")));

        (await _service.GetAllAsync()).Error.Should().BeOfType<EscandalloError.RecetarioNoDisponible>();
    }

    private static IEnumerable<EnlaceIngrediente> EnlacesNoValidos()
    {
        yield return new EnlaceIngrediente { Nombre = " ", ProductoId = 1, ContenidoPorUnidad = 1m };
        yield return new EnlaceIngrediente { Nombre = "Leche", ProductoId = null, ContenidoPorUnidad = 1m };
        yield return new EnlaceIngrediente { Nombre = "Leche", ProductoId = 1, ContenidoPorUnidad = 0m };
        yield return new EnlaceIngrediente { Nombre = "Leche", ProductoId = 1, ContenidoPorUnidad = 1m, SinCoste = true };
        yield return new EnlaceIngrediente { Nombre = "Leche", ProductoId = 1, ContenidoPorUnidad = 1m, Unidad = (UnidadReceta)99 };
    }

    [TestCaseSource(nameof(EnlacesNoValidos))]
    public async Task GuardarEnlace_NoValido_NoLlegaALaBase(EnlaceIngrediente enlace)
    {
        (await _service.GuardarEnlaceAsync(enlace)).Error.Should().BeOfType<EscandalloError.Validation>();
        _repository.Verify(r => r.GuardarEnlaceAsync(It.IsAny<EnlaceIngrediente>()), Times.Never);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public async Task GuardarPrecioVenta_NoPositivo_NoLlegaALaBase(decimal precio)
    {
        (await _service.GuardarPrecioVentaAsync(23, precio)).Error.Should().BeOfType<EscandalloError.Validation>();
        _repository.Verify(r => r.GuardarPrecioVentaAsync(It.IsAny<PrecioVentaReceta>()), Times.Never);
    }
}
