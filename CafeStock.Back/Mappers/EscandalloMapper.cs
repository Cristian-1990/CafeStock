using CafeStock.Back.Entity;
using CafeStock.Back.Models;

namespace CafeStock.Back.Mappers;

public static class EscandalloMapper
{
    public static EnlaceIngrediente ToEnlaceIngrediente(this EnlaceIngredienteEntity entity) => new()
    {
        Id = entity.Id,
        Nombre = entity.Nombre,
        Unidad = entity.Unidad,
        ProductoId = entity.ProductoId,
        ContenidoPorUnidad = entity.ContenidoPorUnidad,
        SinCoste = entity.SinCoste
    };

    public static PrecioVentaReceta ToPrecioVentaReceta(this PrecioVentaRecetaEntity entity) => new()
    {
        RecetaId = entity.RecetaId,
        Precio = entity.Precio
    };

    public static GastosMensuales ToGastosMensuales(this GastosMensualesEntity entity) => new()
    {
        Personal = entity.Personal,
        HorasPagadas = entity.HorasPagadas,
        PorcentajeLocal = entity.PorcentajeLocal,
        Ventas = entity.Ventas
    };
}
