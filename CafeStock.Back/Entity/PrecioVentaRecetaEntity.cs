namespace CafeStock.Back.Entity;

public class PrecioVentaRecetaEntity
{
    /// <summary>Id de la receta en el Recetario. No es una FK: la receta vive en la otra app.</summary>
    public int RecetaId { get; set; }
    public decimal Precio { get; set; }
}
