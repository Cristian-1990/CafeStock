using CafeStock.Back.Errors.Common;
using CafeStock.Back.Models;
using CSharpFunctionalExtensions;
namespace CafeStock.Back.Repositories.Productos.Base;

public interface IProductoRepository
{
    Task<IEnumerable<Producto>> GetAllAsync();
    Task<Result<Producto, DomainError>> GetByIdAsync(int id);

    // Todo lo que cambia StockActual apunta su MovimientoStock en la misma transacción. "usuario" es quién lo hace
    // (null = no se sabe).
    Task<Result<Producto, DomainError>> CreateAsync(Producto producto, string? usuario = null);
    Task<Result<Producto, DomainError>> UpdateAsync(int id, Producto producto, string? usuario = null);
    Task<Result<Producto, DomainError>> DeleteAsync(int id);
    Task<Result<Producto, DomainError>> ConfirmarRecepcionAsync(int id, int cantidadRecibida, string? usuario = null);
    Task<IEnumerable<Producto>> ProductosUrgentes();

    /// <summary>
    /// Actualiza ÚNICAMENTE StockActual, sin tocar ningún otro campo. Pensado para el modo
    /// de recuento restringido (RealizarStock.razor): a diferencia de UpdateAsync, no puede
    /// modificar precio, proveedor, nombre, etc. aunque se llame por error con otros datos.
    /// </summary>
    Task<Result<Producto, DomainError>> ActualizarStockActualAsync(int id, decimal nuevaCantidad, string? usuario = null);

    /// <summary>
    /// Actualiza ÚNICAMENTE PrecioUnitario, sin tocar ningún otro campo. Pensado para la
    /// sincronización automática de precio de referencia tras una recepción de compra
    /// (CompraService.CreateAsync): a diferencia de UpdateAsync, no puede modificar stock,
    /// proveedor, nombre, etc. aunque se llame por error con otros datos.
    /// </summary>
    Task<Result<Producto, DomainError>> ActualizarPrecioUnitarioAsync(int id, decimal nuevoPrecio);

    /// <summary>
    /// Suma (o resta, si delta es negativo) delta a StockActual, sin tocar ningún otro campo.
    /// Pensado para corregir el stock cuando se corrige a posteriori la Cantidad de una
    /// LineaCompra ya registrada (FacturaDetalle.razor): a diferencia de
    /// ActualizarStockActualAsync, no fija un valor absoluto sino que aplica la diferencia
    /// respecto a la cantidad anterior. Falla si el resultado quedaría por debajo de 0.
    /// </summary>
    Task<Result<Producto, DomainError>> AjustarStockActualAsync(int id, int delta, string? usuario = null);
}