namespace CafeStock.Back.Auth;

/// <summary>
/// Quién está usando la app, para apuntarlo en los movimientos de stock. Lo implementa la capa web, que es la que
/// conoce la sesión (UsuarioActual en CafeStock.Blazor). Sin ella, los movimientos se guardan sin usuario.
/// </summary>
public interface IUsuarioActual
{
    /// <summary>Nombre del usuario con la sesión abierta; null si no se sabe.</summary>
    Task<string?> GetNombreAsync();
}
