namespace CafeStock.Back.Models;

/// <summary>
/// Conjunto de días de la semana (se pueden combinar: Martes | Jueves). Lo usan los días de pedido y de
/// reparto de un proveedor, para que "qué toca hoy" se decida con un campo explícito y no leyendo el texto
/// libre de Proveedor.DiaReparto. Se guarda como int en SQLite: cada día es un bit fijo, así que estos
/// valores no se reordenan nunca. Ninguno (0) es el valor de los proveedores que aún no lo tienen rellenado.
/// </summary>
[Flags]
public enum DiasSemana
{
    Ninguno = 0,
    Lunes = 1,
    Martes = 2,
    Miercoles = 4,
    Jueves = 8,
    Viernes = 16,
    Sabado = 32,
    Domingo = 64
}

public static class DiasSemanaExtensions
{
    /// <summary>Los siete días en el orden de una semana española (de lunes a domingo).</summary>
    public static readonly IReadOnlyList<DiasSemana> Semana =
    [
        DiasSemana.Lunes, DiasSemana.Martes, DiasSemana.Miercoles, DiasSemana.Jueves,
        DiasSemana.Viernes, DiasSemana.Sabado, DiasSemana.Domingo
    ];

    /// <summary>El día de la semana de una fecha, como DiasSemana.</summary>
    public static DiasSemana DiaDe(DateOnly fecha) => fecha.DayOfWeek switch
    {
        DayOfWeek.Monday => DiasSemana.Lunes,
        DayOfWeek.Tuesday => DiasSemana.Martes,
        DayOfWeek.Wednesday => DiasSemana.Miercoles,
        DayOfWeek.Thursday => DiasSemana.Jueves,
        DayOfWeek.Friday => DiasSemana.Viernes,
        DayOfWeek.Saturday => DiasSemana.Sabado,
        _ => DiasSemana.Domingo
    };

    /// <summary>Si el conjunto incluye el día de la semana de esa fecha.</summary>
    public static bool Incluye(this DiasSemana dias, DateOnly fecha) => (dias & DiaDe(fecha)) != 0;

    /// <summary>Nombre del día para enseñarlo en pantalla ("Miércoles").</summary>
    public static string Nombre(this DiasSemana dia) => dia switch
    {
        DiasSemana.Lunes => "Lunes",
        DiasSemana.Martes => "Martes",
        DiasSemana.Miercoles => "Miércoles",
        DiasSemana.Jueves => "Jueves",
        DiasSemana.Viernes => "Viernes",
        DiasSemana.Sabado => "Sábado",
        DiasSemana.Domingo => "Domingo",
        _ => string.Empty
    };
}
