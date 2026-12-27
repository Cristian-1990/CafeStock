using CafeStock.Back.Auth;
using CafeStock.Back.Services.Escandallos;

namespace CafeStock.Blazor.Endpoints;

/// <summary>
/// Las fotos del Recetario pasan por aquí en vez de pedirlas el navegador directamente: su dirección puede ser
/// "localhost" en el servidor, y una tablet no llegaría a ella.
/// </summary>
public static class EscandalloEndpoints
{
    public static IEndpointRouteBuilder MapEscandalloEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/escandallo/foto/{recetaId:int}", async (int recetaId, IRecetarioClient recetario, HttpContext http) =>
        {
            if (await recetario.GetFotoAsync(recetaId) is not { } foto)
                return Results.NotFound();

            http.Response.Headers.CacheControl = "private, max-age=3600";
            return Results.Bytes(foto.Contenido, foto.Tipo);
        }).RequireAuthorization(Politicas.Encargado);
        return app;
    }
}
