using CafeStock.Back.Entity;
using CafeStock.Back.Models;

namespace CafeStock.Back.Repositories.MovimientosStock.EfCore;

/// <summary>
/// Única forma de cambiar StockActual: cambia el stock y apunta el movimiento en el mismo contexto, así que el
/// SaveChanges de quien llama guarda las dos cosas o ninguna.
/// </summary>
internal static class MovimientosStockExtensions
{
    public static void CambiarStock(this AppDbContext context, ProductoEntity producto, decimal nuevoStock,
        TipoMovimientoStock tipo, string? usuario)
    {
        var cantidad = nuevoStock - producto.StockActual;
        // Un recuento que cuadra sí se apunta (dice que alguien lo contó); lo demás, solo si cambia algo.
        if (cantidad == 0 && tipo != TipoMovimientoStock.Recuento)
            return;

        producto.StockActual = nuevoStock;
        // También con diferencia 0: así EF comprueba que nadie cambió el stock entre la lectura y el guardado.
        context.Entry(producto).Property(p => p.StockActual).IsModified = true;
        context.Apuntar(producto, cantidad, tipo, usuario);
    }

    /// <summary>Primer movimiento de un producto recién añadido al contexto.</summary>
    public static void ApuntarStockInicial(this AppDbContext context, ProductoEntity producto, string? usuario) =>
        context.Apuntar(producto, producto.StockActual, TipoMovimientoStock.Inicial, usuario);

    private static void Apuntar(this AppDbContext context, ProductoEntity producto, decimal cantidad,
        TipoMovimientoStock tipo, string? usuario) =>
        context.MovimientosStock.Add(new MovimientoStockEntity
        {
            Producto = producto,
            Fecha = DateTime.Now,
            Tipo = tipo,
            Cantidad = cantidad,
            StockResultante = producto.StockActual,
            Usuario = string.IsNullOrWhiteSpace(usuario) ? null : usuario.Trim()
        });
}
