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
}

/// <summary>Lo que le toca a una ración, sin IVA, y lo que queda después de pagarlo todo. Null lo que no se puede calcular.</summary>
public record RepartoGastos(decimal? Personal, decimal? Local, decimal? Queda);
