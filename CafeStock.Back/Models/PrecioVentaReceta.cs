namespace CafeStock.Back.Models;

/// <summary>Precio de carta de una receta, por ración y con IVA. El Recetario no guarda precios.</summary>
public record PrecioVentaReceta
{
    public int RecetaId { get; set; }
    public decimal Precio { get; set; }
}
