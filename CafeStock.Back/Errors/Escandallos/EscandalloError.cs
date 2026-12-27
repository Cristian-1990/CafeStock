using CafeStock.Back.Errors.Common;

namespace CafeStock.Back.Errors.Escandallos;

public abstract record EscandalloError(string Message) : DomainError(Message)
{
    public sealed record RecetarioNoDisponible(string Details)
        : EscandalloError("No se han podido leer las recetas. Comprueba que el Recetario está encendido e inténtalo de nuevo.");

    public sealed record ProductoNoEncontrado(int ProductoId)
        : EscandalloError("No se ha encontrado el producto");

    public sealed record Validation(IEnumerable<string> Errors)
        : EscandalloError($"Errores de validacion:{Environment.NewLine}• {string.Join($"{Environment.NewLine}•", Errors)}");

    public sealed record DatabaseError(string Details)
        : EscandalloError(MensajesError.BaseDeDatos);
}

public static class EscandalloErrors
{
    public static DomainError RecetarioNoDisponible(string details) => new EscandalloError.RecetarioNoDisponible(details);
    public static DomainError ProductoNoEncontrado(int productoId) => new EscandalloError.ProductoNoEncontrado(productoId);
    public static DomainError Validation(IEnumerable<string> errors) => new EscandalloError.Validation(errors);
    public static DomainError DatabaseError(string details) => new EscandalloError.DatabaseError(details);
}
