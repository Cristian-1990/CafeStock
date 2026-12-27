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
                "id": 7, "titulo": "Ice matcha", "categoria": "Bebidas", "raciones": 1,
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
        ])]);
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
    public async Task GetRecetas_RecetarioConErrorOApagado_DevuelveFailure()
    {
        var conError = Cliente(Contesta("", HttpStatusCode.InternalServerError));
        var apagado = Cliente(new RecetarioFalso(() => throw new HttpRequestException("conexión rechazada")));

        (await conError.GetRecetasAsync()).Error.Should().BeOfType<EscandalloError.RecetarioNoDisponible>();
        (await apagado.GetRecetasAsync()).Error.Should().BeOfType<EscandalloError.RecetarioNoDisponible>();
    }
}
