using System.Globalization;
using System.Text.RegularExpressions;
using CafeStock.Back.Models;

namespace CafeStock.Blazor.Services;

/// <summary>Cómo se escriben en pantalla los importes y las cantidades del escandallo.</summary>
public static partial class TextosEscandallo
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

    /// <summary>
    /// Lo que trae el envase según su nombre: "Harina Gallo 2,5 Kg" son 2500 g. Solo es una propuesta que revisa
    /// quien enlaza. Null si no lo dice, si lo dice en otra medida o si hay varios tamaños ("6 x 200 ml").
    /// </summary>
    public static decimal? TamañoEnNombre(string nombre, UnidadReceta unidad)
    {
        var tamaños = Tamaño().Matches(nombre);
        if (tamaños.Count != 1 || Multipack().IsMatch(nombre)) return null;

        var numero = decimal.Parse(tamaños[0].Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        return (tamaños[0].Groups[2].Value.ToLowerInvariant(), unidad) switch
        {
            ("kg", UnidadReceta.Gramos) => numero * 1000,
            ("g", UnidadReceta.Gramos) => numero,
            ("l", UnidadReceta.Mililitros) => numero * 1000,
            ("cl", UnidadReceta.Mililitros) => numero * 10,
            ("ml", UnidadReceta.Mililitros) => numero,
            _ => null
        };
    }

    [GeneratedRegex(@"(?<![\d.,])(\d{1,5}(?:[.,]\d{1,2})?)\s*(kg|g|ml|cl|l)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Tamaño();

    [GeneratedRegex(@"\d\s*[x×]\s*\d", RegexOptions.IgnoreCase)]
    private static partial Regex Multipack();

    /// <summary>El Recetario manda la categoría sin tildes.</summary>
    public static string Categoria(RecetaRecetario receta) => receta.Tipo switch
    {
        CategoriaReceta.Cafe => "Café",
        CategoriaReceta.Reposteria => "Repostería",
        _ => receta.Categoria
    };

    /// <summary>En qué parte de la lista va cada receta.</summary>
    public static string Grupo(CategoriaReceta tipo) => tipo switch
    {
        CategoriaReceta.Cafe or CategoriaReceta.Bebidas => "Bebida",
        CategoriaReceta.Reposteria or CategoriaReceta.Salados => "Comida",
        _ => "Otras"
    };
}
