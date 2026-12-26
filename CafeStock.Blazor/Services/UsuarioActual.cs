using CafeStock.Back.Auth;
using Microsoft.AspNetCore.Components.Authorization;

namespace CafeStock.Blazor.Services;

/// <summary>Quién ha iniciado sesión en esta pestaña, para que el Back lo apunte en los movimientos de stock.</summary>
public sealed class UsuarioActual(AuthenticationStateProvider sesion) : IUsuarioActual
{
    public async Task<string?> GetNombreAsync() => (await sesion.GetAuthenticationStateAsync()).User.Identity?.Name;
}
