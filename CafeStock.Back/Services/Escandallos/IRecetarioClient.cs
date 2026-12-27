using CafeStock.Back.Errors.Common;
using CafeStock.Back.Models;
using CSharpFunctionalExtensions;

namespace CafeStock.Back.Services.Escandallos;

public interface IRecetarioClient
{
    /// <summary>Todas las recetas del Recetario. Failure si no responde o si responde algo que no se entiende.</summary>
    Task<Result<IReadOnlyList<RecetaRecetario>, DomainError>> GetRecetasAsync();
}
