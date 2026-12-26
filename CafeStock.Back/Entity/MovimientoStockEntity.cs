using CafeStock.Back.Models;

namespace CafeStock.Back.Entity;

public class MovimientoStockEntity
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public ProductoEntity? Producto { get; set; }
    public DateTime Fecha { get; set; }
    public TipoMovimientoStock Tipo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal StockResultante { get; set; }
    public string? Usuario { get; set; }
}
