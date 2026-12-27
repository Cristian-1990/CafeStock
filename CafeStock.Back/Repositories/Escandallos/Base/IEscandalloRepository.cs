using CafeStock.Back.Errors.Common;
using CafeStock.Back.Models;
using CSharpFunctionalExtensions;

namespace CafeStock.Back.Repositories.Escandallos.Base;

public interface IEscandalloRepository
{
    Task<IReadOnlyList<EnlaceIngrediente>> GetEnlacesAsync();
    Task<IReadOnlyList<PrecioVentaReceta>> GetPreciosVentaAsync();

    /// <summary>Crea el enlace o cambia el que ya hubiera para ese nombre y unidad. Failure si el producto no existe.</summary>
    Task<Result<EnlaceIngrediente, DomainError>> GuardarEnlaceAsync(EnlaceIngrediente enlace);

    /// <summary>Pone o cambia el precio de venta de una receta.</summary>
    Task<Result<PrecioVentaReceta, DomainError>> GuardarPrecioVentaAsync(PrecioVentaReceta precio);

    /// <summary>Null si todavía no se han puesto.</summary>
    Task<GastosMensuales?> GetGastosAsync();
    Task<Result<GastosMensuales, DomainError>> GuardarGastosAsync(GastosMensuales gastos);
}
