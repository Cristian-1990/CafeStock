using CafeStock.Back.Models;
using CafeStock.Back.Models.Agenda;

namespace CafeStock.Back.Services.Agenda;

/// <summary>
/// Decide qué toca un día a partir de datos que la app ya tiene: los días de pedido y de reparto de cada
/// proveedor, las marcas de "stock hecho, recepción pendiente" (StockRealizado), las compras registradas y
/// el stock de los productos. Función pura: no lee la base de datos ni el reloj, así se puede probar
/// cualquier día de la semana.
///
/// Reglas, por proveedor:
/// - Con marca de stock hecho:
///   · si desde que se hizo ya pasó un día de reparto (sin contar hoy) → Atrasado;
///   · si no, y reparte hoy → Recepcionar (pendiente).
///   · si además la marca es de hoy y hoy es día de pedido → Hacer stock (hecha).
/// - Sin marca:
///   · si reparte hoy y ya hay una compra suya de hoy → Recepcionar (hecha);
///   · si hoy es día de pedido → Hacer stock (pendiente).
/// Los días de pedido son los del proveedor; si no tiene ninguno, el día anterior a cada reparto.
/// Además, si hay productos a cero (con máximo definido), una tarea Agotados con sus nombres.
/// </summary>
public static class CalculadoraAgenda
{
    /// <summary>Cuántos días por delante enseña el avance ("mañana", "jueves"...).</summary>
    public const int DiasDeAvance = 3;

    public static AgendaDia Calcular(
        DateTime ahora,
        IEnumerable<Proveedor> proveedores,
        IEnumerable<StockRealizado> marcas,
        IEnumerable<Compra> compras,
        IEnumerable<Producto> productos)
    {
        var hoy = DateOnly.FromDateTime(ahora);
        var marcasPorProveedor = marcas
            .Where(m => m.ProveedorId != StockRealizado.SinProveedor)
            .GroupBy(m => m.ProveedorId)
            .ToDictionary(g => g.Key, g => g.Max(m => m.Fecha));
        var ultimaCompraDeHoy = compras
            .Where(c => c.ProveedorId is not null && DateOnly.FromDateTime(c.Fecha) == hoy)
            .GroupBy(c => c.ProveedorId!.Value)
            .ToDictionary(g => g.Key, g => g.Max(c => c.Fecha));
        var ordenados = proveedores.OrdenarAlfabeticamente(p => p.Nombre).ToList();

        var tareas = new List<TareaDia>();
        foreach (var proveedor in ordenados)
        {
            var diasPedido = DiasDePedido(proveedor);
            var repartoHoy = proveedor.DiasReparto.Incluye(hoy);

            if (marcasPorProveedor.TryGetValue(proveedor.Id, out var fechaMarca))
            {
                var diaMarca = DateOnly.FromDateTime(fechaMarca);
                if (HuboRepartoEntre(proveedor.DiasReparto, diaMarca, hoy))
                    tareas.Add(Tarea(TipoTarea.Atrasado, proveedor, hecha: false, fechaMarca));
                else if (repartoHoy)
                    tareas.Add(Tarea(TipoTarea.Recepcionar, proveedor, hecha: false, null));

                if (diaMarca == hoy && diasPedido.Incluye(hoy))
                    tareas.Add(Tarea(TipoTarea.HacerStock, proveedor, hecha: true, fechaMarca));
            }
            else
            {
                if (repartoHoy && ultimaCompraDeHoy.TryGetValue(proveedor.Id, out var recibida))
                    tareas.Add(Tarea(TipoTarea.Recepcionar, proveedor, hecha: true, recibida));
                if (diasPedido.Incluye(hoy))
                    tareas.Add(Tarea(TipoTarea.HacerStock, proveedor, hecha: false, null));
            }
        }

        var agotados = productos
            .Where(p => p.StockMaximo > 0 && p.StockActual <= 0)
            .Select(p => p.Nombre)
            .OrdenarAlfabeticamente(n => n)
            .ToList();
        if (agotados.Count > 0)
            tareas.Add(new TareaDia(TipoTarea.Agotados, null, string.Empty, false, null, agotados));

        var ordenadas = tareas
            .OrderBy(t => t.Hecha)
            .ThenBy(t => t.Tipo)
            .ToList();

        return new AgendaDia(hoy, ordenadas, Proximos(hoy, ordenados));
    }

    /// <summary>
    /// Días de pedido de un proveedor: los suyos si los tiene; si no, el día anterior a cada reparto
    /// (lo normal es hacer el stock la víspera de que llegue).
    /// </summary>
    public static DiasSemana DiasDePedido(Proveedor proveedor)
    {
        if (proveedor.DiasPedido != DiasSemana.Ninguno)
            return proveedor.DiasPedido;

        var semana = DiasSemanaExtensions.Semana;
        var resultado = DiasSemana.Ninguno;
        for (var i = 0; i < semana.Count; i++)
        {
            if ((proveedor.DiasReparto & semana[i]) != 0)
                resultado |= semana[(i + semana.Count - 1) % semana.Count];
        }
        return resultado;
    }

    /// <summary>Si algún día estrictamente entre <paramref name="desde"/> y <paramref name="hasta"/> es de reparto.</summary>
    private static bool HuboRepartoEntre(DiasSemana diasReparto, DateOnly desde, DateOnly hasta)
    {
        for (var dia = desde.AddDays(1); dia < hasta; dia = dia.AddDays(1))
        {
            if (diasReparto.Incluye(dia))
                return true;
        }
        return false;
    }

    private static IReadOnlyList<AvisoProximo> Proximos(DateOnly hoy, IReadOnlyList<Proveedor> proveedores)
    {
        var avisos = new List<AvisoProximo>();
        for (var i = 1; i <= DiasDeAvance; i++)
        {
            var dia = hoy.AddDays(i);
            foreach (var proveedor in proveedores)
            {
                if (proveedor.DiasReparto.Incluye(dia))
                    avisos.Add(new AvisoProximo(dia, TipoAviso.Llega, proveedor.Id, proveedor.Nombre));
                if (DiasDePedido(proveedor).Incluye(dia))
                    avisos.Add(new AvisoProximo(dia, TipoAviso.Pedir, proveedor.Id, proveedor.Nombre));
            }
        }
        return avisos;
    }

    private static TareaDia Tarea(TipoTarea tipo, Proveedor proveedor, bool hecha, DateTime? momento) =>
        new(tipo, proveedor.Id, proveedor.Nombre, hecha, momento, []);
}
