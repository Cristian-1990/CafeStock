using System.Globalization;

namespace CafeStock.Back.Infrastructure;

/// <summary>
/// Cultura única de la app: español de España, para que importes y cantidades se escriban igual
/// en todas las pantallas y en todos los equipos ("12,50 €", "1.234,50"), sea cual sea la
/// configuración regional del servidor.
/// En la Pi puede faltar la librería de globalización (ICU) y entonces .NET no conoce "es-ES": en
/// ese caso se usa una copia de la cultura invariante con el formato de números español, que es
/// lo que importa para precios y stock.
/// </summary>
public static class CulturaApp
{
    public const string Nombre = "es-ES";

    public static CultureInfo Crear()
    {
        try
        {
            return CultureInfo.GetCultureInfo(Nombre);
        }
        catch (CultureNotFoundException)
        {
            return CrearRespaldo();
        }
    }

    /// <summary>Formato de números español sobre la cultura invariante (sin depender de ICU).</summary>
    public static CultureInfo CrearRespaldo()
    {
        var cultura = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        var numeros = cultura.NumberFormat;
        numeros.NumberDecimalSeparator = ",";
        numeros.NumberGroupSeparator = ".";
        numeros.CurrencyDecimalSeparator = ",";
        numeros.CurrencyGroupSeparator = ".";
        numeros.PercentDecimalSeparator = ",";
        numeros.PercentGroupSeparator = ".";
        numeros.CurrencySymbol = "€";
        return CultureInfo.ReadOnly(cultura);
    }

    /// <summary>
    /// Fija la cultura por defecto de todos los hilos (incluidos los de los circuitos de Blazor).
    /// Devuelve la cultura aplicada.
    /// </summary>
    public static CultureInfo AplicarPorDefecto()
    {
        var cultura = Crear();
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        CultureInfo.CurrentCulture = cultura;
        CultureInfo.CurrentUICulture = cultura;
        return cultura;
    }
}
