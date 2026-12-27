using System.Net;
using System.Text;
using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Models;
using CafeStock.Back.Services.Escandallos;
using FluentAssertions;

namespace CafeStock.Tests.Services;

[TestFixture]
public class RecetarioHttpClientTest
{
    /// <summary>Un Recetario de mentira que siempre contesta lo mismo.</summary>
    private sealed class RecetarioFalso(Func<HttpResponseMessage> respuesta) : HttpMessageHandler
    {
        public Uri? Pedida { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Pedida = request.RequestUri;
            return Task.FromResult(respuesta());
        }
    }

    private static RecetarioFalso Contesta(string cuerpo, HttpStatusCode estado = HttpStatusCode.OK, string tipo = "application/json") =>
        new(() => new HttpResponseMessage(estado) { Content = new StringContent(cuerpo, Encoding.UTF8, tipo) });

    private static RecetarioHttpClient Cliente(HttpMessageHandler recetario) =>
        new(new HttpClient(recetario) { BaseAddress = new Uri("http://recetario.test") });

    [Test]
    public async Task GetRecetas_LeeElContratoDelRecetario()
    {
        // El mismo JSON que comprueba RecetasApiTest en el Recetario.
        var recetario = Contesta("""
            [{
                "id": 7, "titulo": "Ice matcha", "categoria": "Bebidas", "subgrupo": "Bebidas sin café", "raciones": 1,
                "minutosElaboracion": 3, "minutosHorneado": 15, "minutosEspera": 30,
                "ingredientes": [
                    { "nombre": "Matcha ceremonial", "cantidad": 1.2, "unidad": "Gramos" },
                    { "nombre": "Leche", "cantidad": 240, "unidad": "Mililitros" }
                ]
            }]
            """);

        var recetas = (await Cliente(recetario).GetRecetasAsync()).Value;

        recetario.Pedida.Should().Be("http://recetario.test/api/recetas");
        recetas.Should().BeEquivalentTo([new RecetaRecetario(7, "Ice matcha", "Bebidas", 1,
        [
            new IngredienteReceta("Matcha ceremonial", 1.2m, UnidadReceta.Gramos),
            new IngredienteReceta("Leche", 240m, UnidadReceta.Mililitros)
        ], "Bebidas sin café", 3)]);
    }

    [Test]
    public async Task GetRecetas_RecetarioQueAunNoMandaElSubgrupoNiLosMinutos_FuncionaIgual()
    {
        var recetario = Contesta("""[{ "id": 7, "titulo": "Té", "categoria": "Bebidas", "raciones": 1, "ingredientes": [] }]""");

        var receta = (await Cliente(recetario).GetRecetasAsync()).Value.Single();

        receta.Subgrupo.Should().BeNull();
        receta.MinutosElaboracion.Should().BeNull();
    }

    [TestCase("null", TestName = "Respuesta vacía")]
    [TestCase("<html></html>", TestName = "Una página web")]
    [TestCase("""[{ "id": 7, "titulo": "Ice matcha", "categoria": "Bebidas", "ingredientes": [] }]""", TestName = "Faltan las raciones")]
    [TestCase("""[{ "id": 7, "titulo": "Té", "categoria": "Bebidas", "raciones": 1, "ingredientes": [{ "nombre": "Té", "cantidad": 1, "unidad": "Onzas" }] }]""", TestName = "Unidad desconocida")]
    public async Task GetRecetas_RespuestaQueNoSeEntiende_DevuelveFailure(string cuerpo)
    {
        (await Cliente(Contesta(cuerpo)).GetRecetasAsync()).Error.Should().BeOfType<EscandalloError.RecetarioNoDisponible>();
    }

    [Test]
    public async Task GetFoto_DevuelveLaImagenDeEsaReceta()
    {
        var recetario = Contesta("imagen", tipo: "image/webp");

        var foto = await Cliente(recetario).GetFotoAsync(7);

        recetario.Pedida.Should().Be("http://recetario.test/api/recetas/7/foto");
        foto!.Tipo.Should().Be("image/webp");
        Encoding.UTF8.GetString(foto.Contenido).Should().Be("imagen");
    }

    [Test]
    public async Task GetFoto_SiNoHayONoEsUnaImagen_DevuelveNull()
    {
        (await Cliente(Contesta("", HttpStatusCode.NotFound, "image/webp")).GetFotoAsync(7)).Should().BeNull();
        (await Cliente(Contesta("<script></script>", tipo: "text/html")).GetFotoAsync(7)).Should().BeNull();
        (await Cliente(Contesta("<svg/>", tipo: "image/svg+xml")).GetFotoAsync(7)).Should().BeNull();
        (await Cliente(new RecetarioFalso(() => throw new HttpRequestException("apagado"))).GetFotoAsync(7)).Should().BeNull();
    }

    [Test]
    public async Task GetRecetas_RecetarioConErrorOApagado_DevuelveFailure()
    {
        var conError = Cliente(Contesta("", HttpStatusCode.InternalServerError));
        var apagado = Cliente(new RecetarioFalso(() => throw new HttpRequestException("conexión rechazada")));

        (await conError.GetRecetasAsync()).Error.Should().BeOfType<EscandalloError.RecetarioNoDisponible>();
        (await apagado.GetRecetasAsync()).Error.Should().BeOfType<EscandalloError.RecetarioNoDisponible>();
    }
}
