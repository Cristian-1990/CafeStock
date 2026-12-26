using CafeStock.Back.Entity;
using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.MovimientosStock;
using CafeStock.Back.Infrastructure;
using CafeStock.Back.Mappers;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.MovimientosStock.Base;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace CafeStock.Back.Repositories.MovimientosStock.EfCore;

public class MovimientosStockEfRepository : IMovimientoStockRepository
{
    private readonly string _connectionString;

    public MovimientosStockEfRepository(string connection)
    {
        _connectionString = connection;
    }

    public async Task<Result<IReadOnlyList<MovimientoStock>, DomainError>> GetPorProductoAsync(int productoId, int cantidad)
    {
        await DatabaseInitializer.EnsureInitializedAsync(_connectionString);
        try
        {
            using var context = new AppDbContext(_connectionString);
            // Por Id y no por Fecha: es el orden real en que pasaron, aunque se cambie la hora del equipo.
            var movimientos = await context.MovimientosStock
                .Where(m => m.ProductoId == productoId)
                .OrderByDescending(m => m.Id)
                .Take(cantidad)
                .Select(m => m.ToMovimientoStock())
                .ToListAsync();
            return Result.Success<IReadOnlyList<MovimientoStock>, DomainError>(movimientos);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al leer los movimientos de stock del producto {ProductoId}", productoId);
            return Result.Failure<IReadOnlyList<MovimientoStock>, DomainError>(MovimientoStockErrors.DatabaseError(ex.Message));
        }
    }
}
