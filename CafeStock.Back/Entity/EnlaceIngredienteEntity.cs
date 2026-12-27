using CafeStock.Back.Models;

namespace CafeStock.Back.Entity;

public class EnlaceIngredienteEntity
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public UnidadReceta Unidad { get; set; }
    public int? ProductoId { get; set; }
    public ProductoEntity? Producto { get; set; }
    public decimal ContenidoPorUnidad { get; set; }
    public bool SinCoste { get; set; }

    /// <summary>Nombre sin mayúsculas ni tildes (ver OrdenAlfabetico.Clave): lo que se compara y no se repite.</summary>
    public string Clave { get; set; } = string.Empty;
}
