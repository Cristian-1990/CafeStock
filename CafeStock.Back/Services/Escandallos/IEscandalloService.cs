using CafeStock.Back.Errors.Common;
using CafeStock.Back.Models;
using CSharpFunctionalExtensions;

namespace CafeStock.Back.Services.Escandallos;

public interface IEscandalloService
{
    /// <summary>El coste de todas las recetas del Recetario, por orden alfabético. Failure si el Recetario no responde.</summary>
    Task<Result<IReadOnlyList<Escandallo>, DomainError>> GetAllAsync();

    /// <summary>Enlaza un ingrediente con su producto. Vale para todas las recetas que lo llevan con esa unidad.</summary>
    Task<Result<EnlaceIngrediente, DomainError>> GuardarEnlaceAsync(EnlaceIngrediente enlace);

    /// <summary>Guarda el precio de carta de una receta, por ración y con IVA.</summary>
    Task<Result<PrecioVentaReceta, DomainError>> GuardarPrecioVentaAsync(int recetaId, decimal precio);

    /// <summary>Gastos de personal y local, los mismos para todas las recetas. Null si no se han puesto. Son sueldos: pedirlos solo para el Admin.</summary>
    Task<GastosMensuales?> GetGastosAsync();

    Task<Result<GastosMensuales, DomainError>> GuardarGastosAsync(GastosMensuales gastos);
}
