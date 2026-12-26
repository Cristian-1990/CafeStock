using CSharpFunctionalExtensions;
using CafeStock.Back.Auth;
using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.RegistrosCafe;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.RegistrosCafe.Base;
using CafeStock.Back.Services.Productos;
using Serilog;

namespace CafeStock.Back.Services.RegistrosCafe;

public class RegistroCafeService : IRegistroCafeService
{
    private readonly IRegistroCafeRepository _repository;
    private readonly IProductoService _productoService;
    private readonly IUsuarioActual? _usuarioActual;

    public RegistroCafeService(IRegistroCafeRepository repository, IProductoService productoService, IUsuarioActual? usuarioActual = null)
    {
        _repository = repository;
        _productoService = productoService;
        _usuarioActual = usuarioActual;
    }

    public async Task<IEnumerable<RegistroCafe>> GetUltimosAsync(int cantidad = 20)
    {
        var registros = await _repository.GetUltimosAsync(cantidad);
        var productosPorId = (await _productoService.GetAllAsync()).ToDictionary(p => p.Id);

        return registros
            .Select(r => r with
            {
                ProductoNombre = productosPorId.TryGetValue(r.ProductoId, out var producto) ? producto.Nombre : null
            })
            .ToList();
    }

    public async Task<Result<RegistroCafe, DomainError>> RegistrarVentaAsync(int productoId, string nombreTrabajador)
    {
        if (string.IsNullOrWhiteSpace(nombreTrabajador))
            return Result.Failure<RegistroCafe, DomainError>(
                RegistroCafeErrors.Validation(["El nombre del trabajador es obligatorio"]));

        var resultado = await _repository.RegistrarVentaAsync(productoId, nombreTrabajador.Trim());
        if (resultado.IsSuccess)
            Log.Information("Venta registrada: ProductoId={ProductoId}, NombreTrabajador={NombreTrabajador}",
                productoId, resultado.Value.NombreTrabajador);
        return resultado;
    }

    public Task<IReadOnlyDictionary<int, List<RegistroCafe>>> GetUltimosPorProductoAsync(IReadOnlyCollection<int> productoIds, int porProducto) =>
        _repository.GetUltimosPorProductoAsync(productoIds, porProducto);

    public async Task<Result<RegistroCafe, DomainError>> DeshacerVentaAsync(int registroId)
    {
        var usuario = _usuarioActual is null ? null : await _usuarioActual.GetNombreAsync();
        var resultado = await _repository.DeshacerVentaAsync(registroId, usuario);
        if (resultado.IsSuccess)
            Log.Information("Venta deshecha: RegistroId={RegistroId}, ProductoId={ProductoId}", registroId, resultado.Value.ProductoId);
        return resultado;
    }
}
