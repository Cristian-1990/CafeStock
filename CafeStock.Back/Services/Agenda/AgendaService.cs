using CafeStock.Back.Models.Agenda;
using CafeStock.Back.Services.Compras;
using CafeStock.Back.Services.Productos;
using CafeStock.Back.Services.Proveedores;
using CafeStock.Back.Services.StocksRealizados;

namespace CafeStock.Back.Services.Agenda;

/// <summary>
/// Reúne los datos que necesita <see cref="CalculadoraAgenda"/> y le pasa la hora actual. "Hoy" sale del
/// <see cref="TimeProvider"/> inyectado (hora local), igual que en los informes, para poder probarlo.
/// </summary>
public class AgendaService : IAgendaService
{
    private readonly IProveedorService _proveedores;
    private readonly IStockRealizadoService _stocksRealizados;
    private readonly ICompraService _compras;
    private readonly IProductoService _productos;
    private readonly TimeProvider _reloj;

    public AgendaService(
        IProveedorService proveedores,
        IStockRealizadoService stocksRealizados,
        ICompraService compras,
        IProductoService productos,
        TimeProvider reloj)
    {
        _proveedores = proveedores;
        _stocksRealizados = stocksRealizados;
        _compras = compras;
        _productos = productos;
        _reloj = reloj;
    }

    public async Task<AgendaDia> ObtenerHoyAsync()
    {
        var ahora = _reloj.GetLocalNow().DateTime;
        return CalculadoraAgenda.Calcular(
            ahora,
            await _proveedores.GetAllAsync(),
            await _stocksRealizados.GetMarcasAsync(),
            await _compras.GetAllAsync(),
            await _productos.GetAllAsync());
    }
}
