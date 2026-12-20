namespace CafeStock.Back.Errors.Common;

public abstract record DomainError
{
    public string Message { get; init; } = string.Empty;
    
    protected DomainError(string message)
    {
        Message = message;
    }
}

/// <summary>
/// Textos de error comunes a todas las entidades.
/// </summary>
public static class MensajesError
{
    /// <summary>
    /// Lo que ve el usuario cuando falla la base de datos. El detalle técnico (la excepción de SQLite) no se
    /// enseña en pantalla: queda en el log, que es donde sirve, y en la propiedad Details del error.
    /// </summary>
    public const string BaseDeDatos =
        "No se ha podido completar la operación en la base de datos. Inténtalo de nuevo y, si sigue fallando, avisa a un encargado.";
}
