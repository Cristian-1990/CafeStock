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

    /// <summary>
    /// Reparte los gastos del mes según el precio: si el personal es el 36 % de las ventas, se lleva el 36 % de lo que
    /// se cobra. Null si la receta no tiene margen que repartir.
    /// </summary>
    // shortcut: es una media, no sabe que una receta da más trabajo que otra; para eso harían falta los minutos de cada receta.
    public static RepartoGastos? Repartir(Escandallo escandallo, GastosMensuales gastos)
    {
        if (escandallo is not { Margen: { } margen, PrecioVenta: { } precio } || gastos.Ventas <= 0) return null;

        var parte = precio / (1 + IvaVenta) / gastos.Ventas;
        var personal = gastos.Personal * parte;
        var local = gastos.Local * parte;
        return new RepartoGastos(personal, local, margen - personal - local);
    }

    /// <summary>Lo que cuesta una hora de trabajo. Null si falta el personal o las horas: 0 € parecería un dato bueno.</summary>
    public static decimal? CosteHora(decimal? personal, decimal? horas) =>
        personal > 0 && horas > 0 ? personal / horas : null;

    /// <summary>
    /// El trabajo de hacer una ración. Es un dato aparte: ya va dentro del Personal de <see cref="Repartir"/>, no se suma.
    /// Null si falta algún dato.
    /// </summary>
    public static decimal? CosteDeHacer(RecetaRecetario receta, GastosMensuales gastos) =>
        receta is { MinutosElaboracion: > 0 and var minutos, Raciones: > 0 }
            ? minutos * CosteHora(gastos.Personal, gastos.HorasPagadas) / 60 / receta.Raciones
            : null;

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
