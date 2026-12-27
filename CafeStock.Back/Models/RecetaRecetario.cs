namespace CafeStock.Back.Models;

/// <summary>
/// Receta tal como la entrega el Recetario en /api/recetas. CafeStock no la guarda: la pide cada vez, para que
/// el coste salga siempre de la receta actual.
/// </summary>
public record RecetaRecetario(int Id, string Titulo, string Categoria, int Raciones, List<IngredienteReceta> Ingredientes)
{
    /// <summary>Otra si el Recetario estrena una categoría que aquí aún no se conoce: la receta se ve igual.</summary>
    public CategoriaReceta Tipo => Enum.TryParse<CategoriaReceta>(Categoria, out var tipo) ? tipo : CategoriaReceta.Otra;
}

/// <summary>Las categorías del Recetario, con sus mismos nombres.</summary>
public enum CategoriaReceta
{
    Otra,
    Bebidas,
    Reposteria,
    Salados,
    Cafe
}

public record IngredienteReceta(string Nombre, decimal Cantidad, UnidadReceta Unidad);

/// <summary>Unidades del Recetario. No son las de compra (ver <see cref="UnidadMedida"/>).</summary>
public enum UnidadReceta
{
    Gramos,
    Mililitros,
    Unidades
}
