using System.Security.Claims;
using CafeStock.Back.Auth;
using CafeStock.Back.Infrastructure;
using CafeStock.Back.Models;
using CafeStock.Back.Services.MovimientosStock;
using CafeStock.Back.Services.Productos;
using CafeStock.Blazor.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace CafeStock.Tests.Blazor;

/// <summary>El usuario de la sesión de la web llega a los movimientos de stock.</summary>
[TestFixture]
public class UsuarioActualTest
{
    private sealed class SesionFalsa : AuthenticationStateProvider
    {
        public ClaimsPrincipal Usuario { get; set; } = new(new ClaimsIdentity());
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(Usuario));
    }

    private static ClaimsPrincipal Sesion(string nombre) => new(new ClaimsIdentity([new Claim(ClaimTypes.Name, nombre)], "prueba"));

    [Test]
    public async Task SinSesion_DevuelveNull() =>
        (await new UsuarioActual(new SesionFalsa()).GetNombreAsync()).Should().BeNull();

    /// <summary>Con el contenedor de la app y dos pestañas a la vez: cada recuento lleva el nombre de su sesión.</summary>
    [Test]
    public async Task DosSesionesALaVez_CadaMovimientoLlevaSuUsuario()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"cafestock_test_{Guid.NewGuid()}.db");
        try
        {
            var cs = $"Data Source={ruta}";
            await DatabaseInitializer.EnsureInitializedAsync(cs);
            var servicios = new ServiceCollection();
            servicios.AddLogging();
            servicios.AddCafeStockBack(cs);
            servicios.AddScoped<AuthenticationStateProvider, SesionFalsa>();
            servicios.AddScoped<IUsuarioActual, UsuarioActual>();
            await using var proveedor = servicios.BuildServiceProvider(validateScopes: true);
            await using var marta = proveedor.CreateAsyncScope();
            await using var luis = proveedor.CreateAsyncScope();
            ((SesionFalsa)marta.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()).Usuario = Sesion("Marta");
            ((SesionFalsa)luis.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()).Usuario = Sesion("Luis");

            var leche = (await marta.ServiceProvider.GetRequiredService<IProductoService>()
                .CreateAsync(new Producto { Nombre = "Leche", StockActual = 12, StockMaximo = 20 })).Value;
            (await luis.ServiceProvider.GetRequiredService<IProductoService>().ActualizarStockActualAsync(leche.Id, 11)).IsSuccess.Should().BeTrue();

            var movimientos = (await marta.ServiceProvider.GetRequiredService<IMovimientoStockService>().GetPorProductoAsync(leche.Id)).Value;
            movimientos.Select(m => m.Usuario).Should().BeEquivalentTo("Marta", "Luis");
            movimientos.Single(m => m.Tipo == TipoMovimientoStock.Recuento).Usuario.Should().Be("Luis");
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(ruta);
        }
    }
}
