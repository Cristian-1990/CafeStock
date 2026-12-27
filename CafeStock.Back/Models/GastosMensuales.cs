namespace CafeStock.Back.Models;

/// <summary>Los gastos de la cafetería, además de los ingredientes. Se ponen una vez y valen para todas las recetas. Solo los ve el Admin.</summary>
public record GastosMensuales
{
    /// <summary>Lo que le cuesta a la empresa, de media, una hora de un trabajador.</summary>
    public decimal CosteHora { get; set; }

    /// <summary>Lo que cuesta tener abierto el local una hora: alquiler, luz, seguros y máquinas. 0 si aún no se ha puesto.</summary>
    public decimal CosteHoraLocal { get; set; }
}

/// <summary>Lo que le toca a una ración, sin IVA. Null lo que no se puede calcular.</summary>
/// <param name="Cobrado">El precio de venta sin IVA.</param>
/// <param name="Hacerla">El trabajo de hacerla. Es parte de lo que cuesta, junto a los ingredientes.</param>
/// <param name="Local">El local y las máquinas durante los mismos minutos.</param>
/// <param name="Queda">Lo que queda después de pagar ingredientes, hacerla y local.</param>
public record RepartoGastos(decimal? Cobrado, decimal? Hacerla, decimal? Local, decimal? Queda);
