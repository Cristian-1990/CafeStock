using CafeStock.Back.Models;

namespace CafeStock.Back.Services.Escandallos;

/// <summary>Cálculo puro del coste de una receta, sin base de datos ni red.</summary>
public static class CalculadoraEscandallo
{
    /// <summary>IVA de hostelería (10 %), que va incluido en el precio de carta.</summary>
    public const decimal IvaVenta = 0.10m;

    /// <summary>A partir de aquí se avisa de que la receta sale cara. En hostelería se suele recomendar entre el 25 y el 35 %.</summary>
    public const decimal PorcentajeAlto = 35m;

    /// <summary>
    /// Usa Producto.PrecioUnitario (el último precio pagado) y no el histórico porque responde a "cuánto me
    /// cuesta hacerla hoy", no a lo que costó.
    /// </summary>
    // shortcut: da por hecho que los precios de compra van sin IVA; si alguno lo lleva incluido su coste sale algo alto, hasta que Producto guarde su IVA.
    public static Escandallo Calcular(
        RecetaRecetario receta,
        IReadOnlyDictionary<(string Clave, UnidadReceta Unidad), EnlaceIngrediente> enlaces,
        IReadOnlyDictionary<int, Producto> productos,
        decimal? precioVenta)
    {
        var lineas = receta.Ingredientes.Select(i => CalcularLinea(i, enlaces, productos)).ToList();

        // Sin ingredientes o sin raciones no hay coste que dar: 0 € parecería un dato bueno.
        decimal? coste = lineas.Count > 0 && receta.Raciones > 0 && lineas.All(l => l.Coste is not null)
            ? lineas.Sum(l => l.Coste!.Value) / receta.Raciones
            : null;
        var ventaSinIva = precioVenta > 0 ? precioVenta / (1 + IvaVenta) : null;

        return new Escandallo
        {
            Receta = receta,
            Lineas = lineas,
            CosteRacion = coste,
            PrecioVenta = precioVenta,
            PorcentajeCoste = coste / ventaSinIva * 100,
            Margen = ventaSinIva - coste
        };
    }

    /// <summary>Lo que cuesta una hora de trabajo, igual en todas las recetas. Null si falta algo: 0 € parecería un dato bueno.</summary>
    public static decimal? CosteHora(decimal? personal, decimal? horas) =>
        personal > 0 && horas > 0 ? personal / horas : null;

    /// <summary>
    /// El personal son los minutos de elaboración de la receta por lo que cuesta la hora; el local, un porcentaje del
    /// precio de venta sin IVA.
    /// </summary>
    public static RepartoGastos Repartir(Escandallo escandallo, GastosMensuales gastos)
    {
        var personal = escandallo.Receta is { MinutosElaboracion: > 0 and var minutos, Raciones: > 0 and var raciones }
            ? minutos * CosteHora(gastos.Personal, gastos.HorasPagadas) / 60 / raciones
            : null;
        var local = escandallo.PrecioVenta > 0
            ? escandallo.PrecioVenta / (1 + IvaVenta) * gastos.PorcentajeLocal / 100
            : null;
        return new RepartoGastos(personal, local, escandallo.Margen - personal - local);
    }

    public static (string Clave, UnidadReceta Unidad) ClaveDe(string nombre, UnidadReceta unidad) =>
        (OrdenAlfabetico.Clave(nombre), unidad);

    private static LineaEscandallo CalcularLinea(
        IngredienteReceta ingrediente,
        IReadOnlyDictionary<(string Clave, UnidadReceta Unidad), EnlaceIngrediente> enlaces,
        IReadOnlyDictionary<int, Producto> productos)
    {
        var enlace = enlaces.GetValueOrDefault(ClaveDe(ingrediente.Nombre, ingrediente.Unidad));
        if (enlace is { SinCoste: true })
            return new LineaEscandallo(ingrediente, EstadoLineaEscandallo.SinCoste, null, 0m, enlace);

        if (enlace?.ProductoId is not { } productoId || enlace.ContenidoPorUnidad <= 0
            || !productos.TryGetValue(productoId, out var producto))
            return new LineaEscandallo(ingrediente, EstadoLineaEscandallo.SinEnlazar, null, null, enlace);

        return producto.PrecioUnitario <= 0
            ? new LineaEscandallo(ingrediente, EstadoLineaEscandallo.ProductoSinPrecio, producto, null, enlace)
            : new LineaEscandallo(ingrediente, EstadoLineaEscandallo.Calculada, producto,
                ingrediente.Cantidad / enlace.ContenidoPorUnidad * producto.PrecioUnitario, enlace);
    }
}
