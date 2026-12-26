using CafeStock.Back.Errors.Common;

namespace CafeStock.Back.Errors.MovimientosStock;

public abstract record MovimientoStockError(string Message) : DomainError(Message)
{
    public sealed record Validation(IEnumerable<string> Errors)
        : MovimientoStockError($"Errores de validacion:{Environment.NewLine}• {string.Join($"{Environment.NewLine}•", Errors)}");

    public sealed record DatabaseError(string Details)
        : MovimientoStockError(MensajesError.BaseDeDatos);
}

public static class MovimientoStockErrors
{
    public static DomainError Validation(IEnumerable<string> errors) => new MovimientoStockError.Validation(errors);
    public static DomainError DatabaseError(string details) => new MovimientoStockError.DatabaseError(details);
}
