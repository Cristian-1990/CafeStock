namespace CafeStock.Back.Models;

/// <summary>
/// Por qué cambió el stock. Se guarda como número en SQLite: los valores nuevos van siempre al final.
/// </summary>
public enum TipoMovimientoStock
{
    /// <summary>Punto de partida: el stock que tenía el producto al crearlo o al empezar el historial.</summary>
    Inicial,
    Recuento,
    Recepcion,
    CorreccionCompra,
    VentaCafe,
    VentaCafeDeshecha,
    RecepcionCafe,
    EdicionFicha
}

/// <summary>
/// Un cambio del stock de un producto. Es historial: se crea a la vez que el cambio y no se edita. La suma de
/// las cantidades de un producto es su stock actual.
/// </summary>
public record MovimientoStock
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public DateTime Fecha { get; set; }
    public TipoMovimientoStock Tipo { get; set; }

    /// <summary>Con signo: había 12 y se cuentan 11, -1. Un recuento que cuadra se guarda con 0.</summary>
    public decimal Cantidad { get; set; }

    public decimal StockResultante { get; set; }

    /// <summary>Quién lo hizo; null si no se sabe.</summary>
    public string? Usuario { get; set; }
}
