using CafeStock.Back.Errors.Common;
using CafeStock.Back.Models;
using CSharpFunctionalExtensions;

namespace CafeStock.Back.Services.MovimientosStock;

public interface IMovimientoStockService
{
    /// <summary>
    /// Los últimos movimientos de stock de un producto, del más nuevo al más antiguo. Failure si el producto no
    /// existe o si <paramref name="cantidad"/> no es mayor que 0.
    /// </summary>
    Task<Result<IReadOnlyList<MovimientoStock>, DomainError>> GetPorProductoAsync(int productoId, int cantidad = 50);
}
