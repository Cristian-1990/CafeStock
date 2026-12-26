using CafeStock.Back.Entity;
using CafeStock.Back.Infrastructure;
using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Compras;
using CafeStock.Back.Mappers;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Compras.Base;
using CafeStock.Back.Repositories.MovimientosStock.EfCore;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace CafeStock.Back.Repositories.Compras.EfCore;

public class ComprasEfRepository : ICompraRepository
{
    private readonly string _connectionString;

    public ComprasEfRepository(string connection)
    {
        _connectionString = connection;
    }

    private AppDbContext CreateContext() => new AppDbContext(_connectionString);

    // El esquema lo gestiona DatabaseInitializer (EF Core Migrations); es idempotente y se
    // ejecuta una sola vez por base de datos aunque lo llamen los seis repositorios.
    private Task InitializeAsync() => DatabaseInitializer.EnsureInitializedAsync(_connectionString);

    public async Task<IEnumerable<Compra>> GetAllAsync()
    {
        await InitializeAsync();
        using var context = CreateContext();
        return await context.Compras
            .Include(e => e.Lineas)
            .Select(e => e.ToCompra())
            .ToListAsync();
    }

    public async Task<Result<Compra, DomainError>> CreateAsync(Compra compra)
    {
        await InitializeAsync();
        try
        {
            using var context = CreateContext();
            var entity = compra.ToEntity();
            context.Compras.Add(entity);
            await context.SaveChangesAsync();
            return Result.Success<Compra, DomainError>(entity.ToCompra());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al crear la compra (ProveedorId={ProveedorId})", compra.ProveedorId);
            return Result.Failure<Compra, DomainError>(CompraErrors.DatabaseError(ex.Message));
        }
    }

    public async Task<Result<Compra, DomainError>> RecepcionarAsync(Compra compra, string? usuario = null)
    {
        await InitializeAsync();
        try
        {
            // Concurrencia optimista: StockActual es token de concurrencia (ver AppDbContext). Si otra
            // tablet vende o recibe a la vez, se repite todo desde la lectura con el stock fresco.
            return await ReintentoConcurrencia.EjecutarAsync(async () =>
            {
                using var context = CreateContext();
                var entity = compra.ToEntity();

                foreach (var linea in entity.Lineas)
                {
                    var producto = await context.Productos.FindAsync(linea.ProductoId);
                    if (producto is null)
                        return Result.Failure<Compra, DomainError>(CompraErrors.ProductoNoEncontrado(linea.ProductoId));

                    context.CambiarStock(producto, producto.StockActual + linea.Cantidad, TipoMovimientoStock.Recepcion, usuario);
                    // Captura del excedente sobre el máximo, tal como queda justo tras esta recepción.
                    linea.StockResultanteTrasRecepcion = producto.StockActual;
                    linea.StockMaximoEnMomento = producto.StockMaximo;
                }

                context.Compras.Add(entity);
                await context.SaveChangesAsync(); // una sola transacción: stock, movimientos y compra a la vez
                return Result.Success<Compra, DomainError>(entity.ToCompra());
            });
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al registrar la recepción (ProveedorId={ProveedorId})", compra.ProveedorId);
            return Result.Failure<Compra, DomainError>(CompraErrors.DatabaseError(ex.Message));
        }
    }

    /// <summary>
    /// Actualiza ÚNICAMENTE los datos de facturación (MetodoPago, NumeroFacturaProveedor,
    /// FacturaAdjuntaUrl), sin tocar Fecha, ProveedorId ni las Lineas.
    /// </summary>
    public async Task<Result<Compra, DomainError>> ActualizarDatosFacturaAsync(
        int id, string metodoPago, string numeroFacturaProveedor, string facturaAdjuntaUrl)
    {
        await InitializeAsync();
        using var context = CreateContext();
        var entity = await context.Compras.Include(e => e.Lineas).FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
            return Result.Failure<Compra, DomainError>(CompraErrors.NotFound(id));
        try
        {
            entity.MetodoPago = metodoPago;
            entity.NumeroFacturaProveedor = numeroFacturaProveedor;
            entity.FacturaAdjuntaUrl = facturaAdjuntaUrl;
            await context.SaveChangesAsync();
            return Result.Success<Compra, DomainError>(entity.ToCompra());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al actualizar los datos de facturación de la compra {Id}", id);
            return Result.Failure<Compra, DomainError>(CompraErrors.DatabaseError(ex.Message));
        }
    }

    /// <summary>
    /// Actualiza ÚNICAMENTE Notas, sin tocar ningún otro campo de la compra.
    /// </summary>
    public async Task<Result<Compra, DomainError>> ActualizarNotasAsync(int id, string notas)
    {
        await InitializeAsync();
        using var context = CreateContext();
        var entity = await context.Compras.Include(e => e.Lineas).FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
            return Result.Failure<Compra, DomainError>(CompraErrors.NotFound(id));
        try
        {
            entity.Notas = notas;
            await context.SaveChangesAsync();
            return Result.Success<Compra, DomainError>(entity.ToCompra());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al actualizar las notas de la compra {Id}", id);
            return Result.Failure<Compra, DomainError>(CompraErrors.DatabaseError(ex.Message));
        }
    }

    public async Task<Result<Compra, DomainError>> ActualizarComprasExcepcionalesAsync(int id, string descripcion, decimal importe)
    {
        await InitializeAsync();
        using var context = CreateContext();
        var entity = await context.Compras.Include(e => e.Lineas).FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
            return Result.Failure<Compra, DomainError>(CompraErrors.NotFound(id));
        try
        {
            entity.DescripcionComprasExcepcionales = descripcion;
            entity.ImporteComprasExcepcionales = importe;
            await context.SaveChangesAsync();
            return Result.Success<Compra, DomainError>(entity.ToCompra());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al actualizar las compras excepcionales de la compra {Id}", id);
            return Result.Failure<Compra, DomainError>(CompraErrors.DatabaseError(ex.Message));
        }
    }

    public async Task<Result<LineaCompra, DomainError>> ActualizarPrecioLineaAsync(int lineaCompraId, decimal nuevoPrecio)
    {
        await InitializeAsync();
        using var context = CreateContext();
        var entity = await context.LineasCompra.FindAsync(lineaCompraId);
        if (entity is null)
            return Result.Failure<LineaCompra, DomainError>(CompraErrors.LineaNotFound(lineaCompraId));
        try
        {
            entity.PrecioUnitario = nuevoPrecio;
            await context.SaveChangesAsync();
            return Result.Success<LineaCompra, DomainError>(entity.ToLineaCompra());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al actualizar el precio de la línea de compra {Id}", lineaCompraId);
            return Result.Failure<LineaCompra, DomainError>(CompraErrors.DatabaseError(ex.Message));
        }
    }

    public async Task<Result<LineaCompra, DomainError>> ActualizarCantidadLineaAsync(int lineaCompraId, int nuevaCantidad)
    {
        await InitializeAsync();
        using var context = CreateContext();
        var entity = await context.LineasCompra.FindAsync(lineaCompraId);
        if (entity is null)
            return Result.Failure<LineaCompra, DomainError>(CompraErrors.LineaNotFound(lineaCompraId));
        try
        {
            entity.Cantidad = nuevaCantidad;
            await context.SaveChangesAsync();
            return Result.Success<LineaCompra, DomainError>(entity.ToLineaCompra());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al actualizar la cantidad de la línea de compra {Id}", lineaCompraId);
            return Result.Failure<LineaCompra, DomainError>(CompraErrors.DatabaseError(ex.Message));
        }
    }
}
