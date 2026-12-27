using CafeStock.Back.Models;

namespace CafeStock.Blazor.Services;

/// <summary>Cómo se escriben en pantalla los importes y las cantidades del escandallo.</summary>
public static class TextosEscandallo
{
    /// <summary>Con dos decimales. Lo que no llega a un céntimo se dice, para que no parezca gratis.</summary>
    public static string Euros(decimal importe) =>
        importe is > 0 and < 0.01m ? $"< {0.01m:0.00} €" : $"{importe:0.00} €";

    public static string Cantidad(IngredienteReceta ingrediente) => $"{ingrediente.Cantidad:0.##} {Unidad(ingrediente.Unidad)}";

    public static string Unidad(UnidadReceta unidad) => unidad switch
    {
        UnidadReceta.Gramos => "g",
        UnidadReceta.Mililitros => "ml",
        _ => "ud."
    };

    /// <summary>El Recetario manda la categoría sin tildes.</summary>
    public static string Categoria(string categoria) => categoria switch
    {
        "Cafe" => "Café",
        "Reposteria" => "Repostería",
        _ => categoria
    };
}
