using CafeStock.Back.Entity;
using CafeStock.Back.Models;

namespace CafeStock.Back.Mappers;

public static class MovimientoStockMapper
{
    public static MovimientoStock ToMovimientoStock(this MovimientoStockEntity entity)
    {
        return new MovimientoStock
        {
            Id = entity.Id,
            ProductoId = entity.ProductoId,
            Fecha = entity.Fecha,
            Tipo = entity.Tipo,
            Cantidad = entity.Cantidad,
            StockResultante = entity.StockResultante,
            Usuario = entity.Usuario
        };
    }
}
