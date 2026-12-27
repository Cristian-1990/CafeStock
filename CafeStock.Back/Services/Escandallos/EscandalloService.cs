using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Escandallos.Base;
using CafeStock.Back.Services.Productos;
using CafeStock.Back.Validators.Common;
using CSharpFunctionalExtensions;
using Serilog;

namespace CafeStock.Back.Services.Escandallos;

public class EscandalloService : IEscandalloService
{
    private readonly IRecetarioClient _recetario;
    private readonly IEscandalloRepository _repository;
    private readonly IProductoService _productoService;
    private readonly IValidador<EnlaceIngrediente> _validador;

    public EscandalloService(IRecetarioClient recetario, IEscandalloRepository repository,
        IProductoService productoService, IValidador<EnlaceIngrediente> validador)
    {
        _recetario = recetario;
        _repository = repository;
        _productoService = productoService;
        _validador = validador;
    }

    public async Task<Result<IReadOnlyList<Escandallo>, DomainError>> GetAllAsync()
    {
        var recetas = await _recetario.GetRecetasAsync();
        if (recetas.IsFailure)
            return Result.Failure<IReadOnlyList<Escandallo>, DomainError>(recetas.Error);

        var enlaces = (await _repository.GetEnlacesAsync())
            .ToDictionary(e => CalculadoraEscandallo.ClaveDe(e.Nombre, e.Unidad));
        var precios = (await _repository.GetPreciosVentaAsync()).ToDictionary(p => p.RecetaId, p => p.Precio);
        var productos = (await _productoService.GetAllAsync()).ToDictionary(p => p.Id);

        return Result.Success<IReadOnlyList<Escandallo>, DomainError>(recetas.Value
            .OrdenarAlfabeticamente(r => r.Titulo)
            .Select(r => CalculadoraEscandallo.Calcular(r, enlaces, productos,
                precios.TryGetValue(r.Id, out var precio) ? precio : null))
            .ToList());
    }

    public async Task<Result<EnlaceIngrediente, DomainError>> GuardarEnlaceAsync(EnlaceIngrediente enlace)
    {
        var validacion = _validador.Validar(enlace);
        if (validacion.IsFailure)
            return validacion;

        var resultado = await _repository.GuardarEnlaceAsync(enlace);
        if (resultado.IsSuccess)
            Log.Information("Ingrediente enlazado: {Nombre} ({Unidad}), ProductoId={ProductoId}, Contenido={Contenido}, SinCoste={SinCoste}",
                enlace.Nombre, enlace.Unidad, enlace.ProductoId, enlace.ContenidoPorUnidad, enlace.SinCoste);
        return resultado;
    }

    public async Task<Result<PrecioVentaReceta, DomainError>> GuardarPrecioVentaAsync(int recetaId, decimal precio)
    {
        if (precio <= 0)
            return Result.Failure<PrecioVentaReceta, DomainError>(
                EscandalloErrors.Validation(["El precio de venta debe ser mayor que 0"]));

        var resultado = await _repository.GuardarPrecioVentaAsync(new PrecioVentaReceta { RecetaId = recetaId, Precio = precio });
        if (resultado.IsSuccess)
            Log.Information("Precio de venta guardado: RecetaId={RecetaId}, Precio={Precio}", recetaId, precio);
        return resultado;
    }

    public Task<GastosMensuales?> GetGastosAsync() => _repository.GetGastosAsync();

    public async Task<Result<GastosMensuales, DomainError>> GuardarGastosAsync(GastosMensuales gastos)
    {
        List<string> errores = [];
        if (gastos.Personal <= 0)
            errores.Add("El gasto de personal debe ser mayor que 0");
        if (gastos.HorasPagadas is not > 0)
            errores.Add("Las horas de trabajo del mes deben ser mayores que 0");
        if (gastos.Ventas <= 0)
            errores.Add("Las ventas del mes deben ser mayores que 0");
        if (gastos.PorcentajeLocal is < 0 or > 100)
            errores.Add("El local y las máquinas deben estar entre el 0 y el 100 %");
        if (errores.Count > 0)
            return Result.Failure<GastosMensuales, DomainError>(EscandalloErrors.Validation(errores));

        var resultado = await _repository.GuardarGastosAsync(gastos);
        if (resultado.IsSuccess)
            Log.Information("Gastos mensuales del escandallo guardados");   // sin importes ni horas: son sueldos
        return resultado;
    }
}
