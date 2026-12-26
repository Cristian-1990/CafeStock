using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.MovimientosStock;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.MovimientosStock.Base;
using CafeStock.Back.Services.Productos;
using CSharpFunctionalExtensions;

namespace CafeStock.Back.Services.MovimientosStock;

public class MovimientoStockService : IMovimientoStockService
{
    private readonly IMovimientoStockRepository _repository;
    private readonly IProductoService _productos;

    public MovimientoStockService(IMovimientoStockRepository repository, IProductoService productos)
    {
        _repository = repository;
        _productos = productos;
    }

    public async Task<Result<IReadOnlyList<MovimientoStock>, DomainError>> GetPorProductoAsync(int productoId, int cantidad = 50)
    {
        if (cantidad <= 0)
            return Result.Failure<IReadOnlyList<MovimientoStock>, DomainError>(
                MovimientoStockErrors.Validation(["La cantidad de movimientos debe ser mayor que 0"]));

        var producto = await _productos.GetByIdAsync(productoId);
        if (producto.IsFailure)
            return Result.Failure<IReadOnlyList<MovimientoStock>, DomainError>(producto.Error);

        return await _repository.GetPorProductoAsync(productoId, cantidad);
    }
}
