namespace CafeStock.Back.Models;

/// <summary>Lo que cuesta tener la cafetería abierta un mes y lo que se vende. Todo sin IVA. Solo lo ve el Admin.</summary>
public record GastosMensuales
{
    /// <summary>Sueldos con Seguridad Social.</summary>
    public decimal Personal { get; set; }

    /// <summary>Alquiler, suministros, seguros y máquinas.</summary>
    public decimal Local { get; set; }

    public decimal Ventas { get; set; }

    /// <summary>Horas pagadas entre todos. Null si no se han puesto: el resto se calcula igual.</summary>
    public decimal? HorasPagadas { get; set; }
}

/// <summary>Parte del personal y del local que le toca a una ración, y lo que queda después de pagarlo todo. Sin IVA.</summary>
public record RepartoGastos(decimal Personal, decimal Local, decimal Queda);
