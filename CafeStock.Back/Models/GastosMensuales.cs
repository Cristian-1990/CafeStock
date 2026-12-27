namespace CafeStock.Back.Models;

/// <summary>Los gastos de la cafetería. Se ponen una vez y valen para todas las recetas. Sin IVA. Solo los ve el Admin.</summary>
public record GastosMensuales
{
    /// <summary>Sueldos de un mes con Seguridad Social.</summary>
    public decimal Personal { get; set; }

    /// <summary>Horas pagadas al mes entre todos. Null en los gastos guardados antes de pedirlas.</summary>
    public decimal? HorasPagadas { get; set; }

    /// <summary>Parte del precio de venta que se va en el local y las máquinas. Es una aproximación.</summary>
    public decimal PorcentajeLocal { get; set; } = 30m;

    /// <summary>Lo que vende la cafetería en un mes. Dice qué parte de cada venta se va en personal.</summary>
    public decimal Ventas { get; set; }
}

/// <summary>Lo que le toca a una ración, sin IVA. Null lo que no se puede calcular.</summary>
/// <param name="Hacerla">El trabajo de hacerla. Es parte de lo que cuesta, junto a los ingredientes.</param>
/// <param name="RestoPersonal">El personal que no está haciendo recetas: cobrar, servir, limpiar.</param>
/// <param name="Queda">Lo que queda después de pagarlo todo.</param>
public record RepartoGastos(decimal? Hacerla, decimal? RestoPersonal, decimal? Local, decimal? Queda);
