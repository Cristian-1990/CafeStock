namespace CafeStock.Back.Models;

/// <summary>
/// Receta tal como la entrega el Recetario en /api/recetas. CafeStock no la guarda: la pide cada vez, para que
/// el coste salga siempre de la receta actual.
/// </summary>
/// <param name="Subgrupo">"Rellenos", "Tartas"... Null si el Recetario no la agrupa o es una versión que aún no lo manda.</param>
/// <param name="MinutosElaboracion">Trabajo de la receta entera, sin horno ni esperas. Null si el Recetario aún no lo manda.</param>
public record RecetaRecetario(int Id, string Titulo, string Categoria, int Raciones, List<IngredienteReceta> Ingredientes, string? Subgrupo = null,
    int? MinutosElaboracion = null)
{
    /// <summary>Otra si el Recetario estrena una categoría que aquí aún no se conoce: la receta se ve igual.</summary>
    public CategoriaReceta Tipo => Enum.TryParse<CategoriaReceta>(Categoria, out var tipo) ? tipo : CategoriaReceta.Otra;

    /// <summary>En qué parte del escandallo sale.</summary>
    public GrupoReceta Grupo => Tipo switch
    {
        CategoriaReceta.Cafe or CategoriaReceta.Bebidas => GrupoReceta.Bebida,
        CategoriaReceta.Reposteria or CategoriaReceta.Salados => GrupoReceta.Comida,
        _ => GrupoReceta.Otras
    };
}

/// <summary>El orden es el de la pantalla.</summary>
public enum GrupoReceta
{
    Bebida,
    Comida,
    Otras
}

/// <summary>Las categorías del Recetario, con sus mismos nombres. No se guarda; el orden es el de la pantalla.</summary>
public enum CategoriaReceta
{
    Cafe,
    Bebidas,
    Reposteria,
    Salados,
    Otra
}

public record IngredienteReceta(string Nombre, decimal Cantidad, UnidadReceta Unidad);

/// <summary>Unidades del Recetario. No son las de compra (ver <see cref="UnidadMedida"/>).</summary>
public enum UnidadReceta
{
    Gramos,
    Mililitros,
    Unidades
}
