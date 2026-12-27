using CafeStock.Back.Entity;
using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Escandallos;
using CafeStock.Back.Infrastructure;
using CafeStock.Back.Mappers;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Escandallos.Base;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace CafeStock.Back.Repositories.Escandallos.EfCore;

public class EscandallosEfRepository : IEscandalloRepository
{
    private readonly string _connectionString;

    public EscandallosEfRepository(string connection)
    {
        _connectionString = connection;
    }

    private AppDbContext CreateContext() => new AppDbContext(_connectionString);

    private Task InitializeAsync() => DatabaseInitializer.EnsureInitializedAsync(_connectionString);

    public async Task<IReadOnlyList<EnlaceIngrediente>> GetEnlacesAsync()
    {
        await InitializeAsync();
        using var context = CreateContext();
        return await context.EnlacesIngrediente.Select(e => e.ToEnlaceIngrediente()).ToListAsync();
    }

    public async Task<IReadOnlyList<PrecioVentaReceta>> GetPreciosVentaAsync()
    {
        await InitializeAsync();
        using var context = CreateContext();
        return await context.PreciosVentaReceta.Select(e => e.ToPrecioVentaReceta()).ToListAsync();
    }

    public async Task<Result<EnlaceIngrediente, DomainError>> GuardarEnlaceAsync(EnlaceIngrediente enlace)
    {
        await InitializeAsync();
        using var context = CreateContext();
        try
        {
            if (enlace.ProductoId is { } productoId && !await context.Productos.AnyAsync(p => p.Id == productoId))
                return Result.Failure<EnlaceIngrediente, DomainError>(EscandalloErrors.ProductoNoEncontrado(productoId));

            var clave = OrdenAlfabetico.Clave(enlace.Nombre);
            var entity = await context.EnlacesIngrediente
                .FirstOrDefaultAsync(e => e.Clave == clave && e.Unidad == enlace.Unidad);
            if (entity is null)
            {
                entity = new EnlaceIngredienteEntity { Clave = clave, Unidad = enlace.Unidad };
                context.EnlacesIngrediente.Add(entity);
            }
            entity.Nombre = enlace.Nombre.Trim();
            entity.ProductoId = enlace.ProductoId;
            entity.ContenidoPorUnidad = enlace.ContenidoPorUnidad;
            entity.SinCoste = enlace.SinCoste;

            await context.SaveChangesAsync();
            return Result.Success<EnlaceIngrediente, DomainError>(entity.ToEnlaceIngrediente());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al enlazar el ingrediente {Nombre}", enlace.Nombre);
            return Result.Failure<EnlaceIngrediente, DomainError>(EscandalloErrors.DatabaseError(ex.Message));
        }
    }

    public async Task<Result<PrecioVentaReceta, DomainError>> GuardarPrecioVentaAsync(PrecioVentaReceta precio)
    {
        await InitializeAsync();
        using var context = CreateContext();
        try
        {
            var entity = await context.PreciosVentaReceta.FindAsync(precio.RecetaId);
            if (entity is null)
            {
                entity = new PrecioVentaRecetaEntity { RecetaId = precio.RecetaId };
                context.PreciosVentaReceta.Add(entity);
            }
            entity.Precio = precio.Precio;

            await context.SaveChangesAsync();
            return Result.Success<PrecioVentaReceta, DomainError>(entity.ToPrecioVentaReceta());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al guardar el precio de venta de la receta {RecetaId}", precio.RecetaId);
            return Result.Failure<PrecioVentaReceta, DomainError>(EscandalloErrors.DatabaseError(ex.Message));
        }
    }

    public async Task<GastosMensuales?> GetGastosAsync()
    {
        await InitializeAsync();
        using var context = CreateContext();
        return (await context.GastosMensuales.FindAsync(GastosMensualesEntity.IdUnico))?.ToGastosMensuales();
    }

    public async Task<Result<GastosMensuales, DomainError>> GuardarGastosAsync(GastosMensuales gastos)
    {
        await InitializeAsync();
        using var context = CreateContext();
        try
        {
            var entity = await context.GastosMensuales.FindAsync(GastosMensualesEntity.IdUnico);
            if (entity is null)
            {
                entity = new GastosMensualesEntity();
                context.GastosMensuales.Add(entity);
            }
            entity.Personal = gastos.Personal;
            entity.HorasPagadas = gastos.HorasPagadas;
            entity.PorcentajeLocal = gastos.PorcentajeLocal;
            entity.Ventas = gastos.Ventas;

            await context.SaveChangesAsync();
            return Result.Success<GastosMensuales, DomainError>(entity.ToGastosMensuales());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al guardar los gastos mensuales");
            return Result.Failure<GastosMensuales, DomainError>(EscandalloErrors.DatabaseError(ex.Message));
        }
    }
}
