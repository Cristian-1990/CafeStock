namespace CafeStock.Back.Models.Agenda;

/// <summary>
/// Qué tipo de cosa toca hacer. Solo vive en memoria (no se guarda en la base de datos); el orden de los
/// valores es el orden en que se enseñan en la pantalla Hoy toca, de lo más urgente a lo menos.
/// </summary>
public enum TipoTarea
{
    /// <summary>Se hizo el stock y se pidió, el día de reparto ya pasó y aún no se ha recepcionado.</summary>
    Atrasado,

    /// <summary>El proveedor reparte hoy y hay pedido pendiente: toca recepcionar.</summary>
    Recepcionar,

    /// <summary>Hoy es día de pedido del proveedor: toca hacer su stock (y con él, el pedido).</summary>
    HacerStock,

    /// <summary>Productos que se han quedado a cero.</summary>
    Agotados
}

/// <summary>
/// Una cosa que toca hoy. Lleva solo datos; la pantalla compone el texto.
/// </summary>
/// <param name="Tipo">Qué hay que hacer.</param>
/// <param name="ProveedorId">Proveedor al que se refiere (null en Agotados).</param>
/// <param name="ProveedorNombre">Su nombre, ya resuelto (vacío en Agotados).</param>
/// <param name="Hecha">Si ya se ha hecho hoy (se tacha sola, nadie la marca a mano).</param>
/// <param name="Momento">
/// Atrasado: cuándo se hizo el stock. Hecha: cuándo se hizo. Pendiente: null.
/// </param>
/// <param name="Productos">En Agotados, los nombres de los productos a cero (A–Z). Vacío en el resto.</param>
public record TareaDia(
    TipoTarea Tipo,
    int? ProveedorId,
    string ProveedorNombre,
    bool Hecha,
    DateTime? Momento,
    IReadOnlyList<string> Productos);

/// <summary>Qué hay que hacer en un día próximo.</summary>
public enum TipoAviso
{
    Pedir,
    Llega
}

/// <summary>Un aviso de los próximos días ("el jueves llega Alcampo").</summary>
public record AvisoProximo(DateOnly Fecha, TipoAviso Tipo, int ProveedorId, string ProveedorNombre);

/// <summary>Lo que toca un día concreto y lo que viene los días siguientes.</summary>
public record AgendaDia(DateOnly Fecha, IReadOnlyList<TareaDia> Tareas, IReadOnlyList<AvisoProximo> Proximos)
{
    public int Total => Tareas.Count;
    public int Hechas => Tareas.Count(t => t.Hecha);
}
