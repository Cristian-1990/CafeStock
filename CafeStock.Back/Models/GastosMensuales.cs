namespace CafeStock.Back.Models;

/// <summary>Los gastos de la cafetería, además de los ingredientes. Se ponen una vez y valen para todas las recetas. Solo los ve el Admin.</summary>
public record GastosMensuales
{
    /// <summary>Lo que le cuesta a la empresa, de media, una hora de un trabajador.</summary>
    public decimal CosteHora { get; set; }

    /// <summary>Parte del precio de venta que se va en el local y las máquinas. Es una aproximación.</summary>
    public decimal PorcentajeLocal { get; set; } = 30m;
}

/// <summary>Lo que le toca a una ración, sin IVA. Null lo que no se puede calcular.</summary>
/// <param name="Hacerla">El trabajo de hacerla. Es parte de lo que cuesta, junto a los ingredientes.</param>
/// <param name="Queda">Lo que queda después de pagar ingredientes, hacerla y local.</param>
public record RepartoGastos(decimal? Hacerla, decimal? Local, decimal? Queda);
