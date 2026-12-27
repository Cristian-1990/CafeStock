namespace CafeStock.Back.Models;

/// <summary>Lo que cuesta una receta con los precios de compra actuales. Importes sin IVA salvo PrecioVenta.</summary>
public record Escandallo
{
    public required RecetaRecetario Receta { get; init; }
    public required IReadOnlyList<LineaEscandallo> Lineas { get; init; }

    /// <summary>Coste de una ración. Null si falta algún ingrediente: un total a medias parecería bueno.</summary>
    public decimal? CosteRacion { get; init; }

    /// <summary>Precio de carta por ración, con IVA. Null si no se ha puesto.</summary>
    public decimal? PrecioVenta { get; init; }

    /// <summary>Parte del precio de venta sin IVA que se va en ingredientes (25 = 25 %).</summary>
    public decimal? PorcentajeCoste { get; init; }

    /// <summary>Lo que queda por ración, sin IVA, después de pagar los ingredientes.</summary>
    public decimal? Margen { get; init; }

    public bool Completo => CosteRacion is not null;
}

/// <summary>Un ingrediente de la receta entera (no por ración). Coste es null si no se puede calcular y Enlace si no se ha enlazado.</summary>
public record LineaEscandallo(IngredienteReceta Ingrediente, EstadoLineaEscandallo Estado, Producto? Producto, decimal? Coste,
    EnlaceIngrediente? Enlace);

public enum EstadoLineaEscandallo
{
    Calculada,
    SinCoste,
    SinEnlazar,
    ProductoSinPrecio
}
