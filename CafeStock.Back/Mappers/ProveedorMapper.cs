using CafeStock.Back.Entity;
using CafeStock.Back.Models;
namespace CafeStock.Back.Mappers;

public static class ProveedorMapper
{
    public static ProveedorEntity ToEntity(this Proveedor proveedor)
    {
        return new ProveedorEntity
        {
            Id = proveedor.Id,
            Nombre = proveedor.Nombre,
            ImagenUrl = proveedor.ImagenUrl,
            Telefono = proveedor.Telefono,
            PersonaContacto = proveedor.PersonaContacto,
            Email = proveedor.Email,
            DiaReparto = proveedor.DiaReparto,
            DiasPedido = proveedor.DiasPedido,
            DiasReparto = proveedor.DiasReparto,
            Notas = proveedor.Notas,
            Direccion = proveedor.Direccion,
            NifCif = proveedor.NifCif,
            EsSupermercadoGenerico = proveedor.EsSupermercadoGenerico,
            AgruparPorTipoUnidad = proveedor.AgruparPorTipoUnidad,
            PrecioUnitarioAltaPrecision = proveedor.PrecioUnitarioAltaPrecision,
            Color = proveedor.Color,
        };
    }

    public static Proveedor ToProveedor(this ProveedorEntity entity)
    {
        return new Proveedor
        {
            Id = entity.Id,
            Nombre = entity.Nombre,
            ImagenUrl = entity.ImagenUrl,
            Telefono = entity.Telefono,
            PersonaContacto = entity.PersonaContacto,
            Email = entity.Email,
            DiaReparto = entity.DiaReparto,
            DiasPedido = entity.DiasPedido,
            DiasReparto = entity.DiasReparto,
            Notas = entity.Notas,
            Direccion = entity.Direccion,
            NifCif = entity.NifCif,
            EsSupermercadoGenerico = entity.EsSupermercadoGenerico,
            AgruparPorTipoUnidad = entity.AgruparPorTipoUnidad,
            PrecioUnitarioAltaPrecision = entity.PrecioUnitarioAltaPrecision,
            Color = entity.Color
        };
    }
}
