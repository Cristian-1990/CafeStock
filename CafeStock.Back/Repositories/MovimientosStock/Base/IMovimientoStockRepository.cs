using CafeStock.Back.Errors.Common;
using CafeStock.Back.Models;
using CSharpFunctionalExtensions;

namespace CafeStock.Back.Repositories.MovimientosStock.Base;

/// <summary>
/// Solo lectura: los movimientos los crea quien cambia el stock, en la misma transacción
/// (ver <see cref="CafeStock.Back.Repositories.MovimientosStock.EfCore.MovimientosStockExtensions"/>).
/// </summary>
public interface IMovimientoStockRepository
{
    /// <summary>Los últimos movimientos de un producto, del más nuevo al más antiguo.</summary>
    Task<Result<IReadOnlyList<MovimientoStock>, DomainError>> GetPorProductoAsync(int productoId, int cantidad);
}
