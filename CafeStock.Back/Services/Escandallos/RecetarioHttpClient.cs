using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Models;
using CSharpFunctionalExtensions;
using Serilog;

namespace CafeStock.Back.Services.Escandallos;

public class RecetarioHttpClient : IRecetarioClient
{
    // Estricto a propósito: si falta un campo o llega una unidad desconocida es mejor un aviso que un coste mal hecho.
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly HttpClient _http;

    public RecetarioHttpClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<Result<IReadOnlyList<RecetaRecetario>, DomainError>> GetRecetasAsync()
    {
        try
        {
            var recetas = await _http.GetFromJsonAsync<List<RecetaRecetario>>("api/recetas", Opciones)
                          ?? throw new JsonException("La respuesta está vacía");
            return Result.Success<IReadOnlyList<RecetaRecetario>, DomainError>(recetas);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al leer las recetas del Recetario en {Url}", _http.BaseAddress);
            return Result.Failure<IReadOnlyList<RecetaRecetario>, DomainError>(EscandalloErrors.RecetarioNoDisponible(ex.Message));
        }
    }
}
