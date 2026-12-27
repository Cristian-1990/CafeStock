namespace CafeStock.Back.Models;

/// <summary>
/// Receta tal como la entrega el Recetario en /api/recetas. CafeStock no la guarda: la pide cada vez, para que
/// el coste salga siempre de la receta actual.
/// </summary>
public record RecetaRecetario(int Id, string Titulo, string Categoria, int Raciones, List<IngredienteReceta> Ingredientes);

public record IngredienteReceta(string Nombre, decimal Cantidad, UnidadReceta Unidad);

/// <summary>Unidades del Recetario. No son las de compra (ver <see cref="UnidadMedida"/>).</summary>
public enum UnidadReceta
{
    Gramos,
    Mililitros,
    Unidades
}
