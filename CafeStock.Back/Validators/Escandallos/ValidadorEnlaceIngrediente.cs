using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Models;
using CafeStock.Back.Validators.Common;
using CSharpFunctionalExtensions;

namespace CafeStock.Back.Validators.Escandallos;

public class ValidadorEnlaceIngrediente : IValidador<EnlaceIngrediente>
{
    public Result<EnlaceIngrediente, DomainError> Validar(EnlaceIngrediente enlace)
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(enlace.Nombre))
            errores.Add("Falta el nombre del ingrediente");
        if (!Enum.IsDefined(enlace.Unidad))
            errores.Add("La unidad no es válida");
        if (enlace.SinCoste && enlace.ProductoId is not null)
            errores.Add("Un ingrediente que no cuenta para el coste no lleva producto");
        if (!enlace.SinCoste && enlace.ProductoId is null)
            errores.Add("Elige el producto que se compra");
        if (!enlace.SinCoste && enlace.ContenidoPorUnidad <= 0)
            errores.Add("Lo que trae cada unidad de compra debe ser mayor que 0");

        return errores.Count > 0
            ? Result.Failure<EnlaceIngrediente, DomainError>(EscandalloErrors.Validation(errores))
            : Result.Success<EnlaceIngrediente, DomainError>(enlace);
    }
}
