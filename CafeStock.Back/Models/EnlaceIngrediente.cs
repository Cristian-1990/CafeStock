namespace CafeStock.Back.Models;

/// <summary>
/// Une un ingrediente del Recetario con el producto que se compra. Se enlaza por nombre y unidad porque el
/// Recetario cambia el Id de los ingredientes cada vez que se edita la receta. Si allí se renombra uno, aquí
/// queda "sin enlazar" y el coste sale incompleto, nunca equivocado.
/// </summary>
public record EnlaceIngrediente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public UnidadReceta Unidad { get; set; }

    /// <summary>Null si no cuenta para el coste, o si el producto se borró después de enlazarlo.</summary>
    public int? ProductoId { get; set; }

    /// <summary>
    /// Cuánto trae una unidad de compra del producto, en la unidad de la receta: 1000 si la leche se compra por
    /// litros y la receta va en ml; 250 si de un kilo de tomate salen 250 rodajas.
    /// </summary>
    public decimal ContenidoPorUnidad { get; set; }

    /// <summary>
    /// El ingrediente no cuesta nada que merezca contar (agua, hielo). Campo aparte y no "ProductoId null", que
    /// también pasa al borrar el producto y entonces el coste sí está incompleto.
    /// </summary>
    public bool SinCoste { get; set; }
}
