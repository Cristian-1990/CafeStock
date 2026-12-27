namespace CafeStock.Back.Entity;

/// <summary>Una sola fila: los gastos de la cafetería, no un histórico por meses.</summary>
public class GastosMensualesEntity
{
    public const int IdUnico = 1;

    public int Id { get; set; } = IdUnico;
    public decimal CosteHora { get; set; }
    public decimal PorcentajeLocal { get; set; }
}
