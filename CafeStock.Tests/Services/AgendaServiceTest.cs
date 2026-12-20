using CafeStock.Back.Models;
using CafeStock.Back.Models.Agenda;
using CafeStock.Back.Services.Agenda;
using CafeStock.Back.Services.Compras;
using CafeStock.Back.Services.Productos;
using CafeStock.Back.Services.Proveedores;
using CafeStock.Back.Services.StocksRealizados;
using FluentAssertions;
using Moq;

namespace CafeStock.Tests.Services;

[TestFixture]
public class AgendaServiceTest
{
    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(ahora, DateTimeKind.Utc));
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    [Test]
    public async Task ObtenerHoyAsync_UsaElRelojYLosDatosDeLosServicios()
    {
        // Arrange: martes; Priegola reparte hoy y su stock se hizo ayer
        var martes = new DateTime(2026, 12, 22, 10, 0, 0);
        var proveedores = new Mock<IProveedorService>();
        proveedores.Setup(s => s.GetAllAsync())
            .ReturnsAsync([new Proveedor { Id = 1, Nombre = "Priegola", DiasReparto = DiasSemana.Martes }]);
        var stocks = new Mock<IStockRealizadoService>();
        stocks.Setup(s => s.GetMarcasAsync())
            .ReturnsAsync([new StockRealizado { ProveedorId = 1, Fecha = martes.AddDays(-1) }]);
        var compras = new Mock<ICompraService>();
        compras.Setup(s => s.GetAllAsync()).ReturnsAsync([]);
        var productos = new Mock<IProductoService>();
        productos.Setup(s => s.GetAllAsync()).ReturnsAsync([]);
        var service = new AgendaService(proveedores.Object, stocks.Object, compras.Object, productos.Object, new RelojFijo(martes));

        // Act
        var agenda = await service.ObtenerHoyAsync();

        // Assert
        agenda.Fecha.Should().Be(DateOnly.FromDateTime(martes));
        agenda.Tareas.Should().ContainSingle().Which.Tipo.Should().Be(TipoTarea.Recepcionar);
    }
}
