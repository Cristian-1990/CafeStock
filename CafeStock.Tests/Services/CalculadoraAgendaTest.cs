using CafeStock.Back.Models;
using CafeStock.Back.Models.Agenda;
using CafeStock.Back.Services.Agenda;
using FluentAssertions;

namespace CafeStock.Tests.Services;

[TestFixture]
public class CalculadoraAgendaTest
{
    // Martes 22 de diciembre de 2026, a media mañana.
    private static readonly DateTime Martes = new(2026, 12, 22, 10, 30, 0);
    private static readonly DateTime Lunes = Martes.AddDays(-1);
    private static readonly DateTime Viernes = Martes.AddDays(-4);

    private static Proveedor Proveedor(int id, string nombre, DiasSemana reparto, DiasSemana pedido = DiasSemana.Ninguno) =>
        new() { Id = id, Nombre = nombre, DiasReparto = reparto, DiasPedido = pedido };

    private static StockRealizado Marca(int proveedorId, DateTime fecha) => new() { ProveedorId = proveedorId, Fecha = fecha };

    private static AgendaDia Calcular(
        IEnumerable<Proveedor> proveedores,
        IEnumerable<StockRealizado>? marcas = null,
        IEnumerable<Compra>? compras = null,
        IEnumerable<Producto>? productos = null,
        DateTime? ahora = null) =>
        CalculadoraAgenda.Calcular(ahora ?? Martes, proveedores, marcas ?? [], compras ?? [], productos ?? []);

    [Test]
    public void FechaDeLosTests_EsMartes()
    {
        // Assert
        Martes.DayOfWeek.Should().Be(DayOfWeek.Tuesday);
    }

    [Test]
    public void Calcular_RepartoHoyConStockHecho_TocaRecepcionar()
    {
        // Arrange
        var priegola = Proveedor(1, "Priegola", DiasSemana.Martes);

        // Act
        var agenda = Calcular([priegola], [Marca(1, Lunes)]);

        // Assert
        agenda.Tareas.Should().ContainSingle()
            .Which.Should().Match<TareaDia>(t => t.Tipo == TipoTarea.Recepcionar && !t.Hecha && t.ProveedorId == 1);
    }

    [Test]
    public void Calcular_RepartoHoySinStockHechoNiCompra_NoTocaRecepcionar()
    {
        // Arrange
        var priegola = Proveedor(1, "Priegola", DiasSemana.Martes, pedido: DiasSemana.Viernes);

        // Act
        var agenda = Calcular([priegola]);

        // Assert
        agenda.Tareas.Should().BeEmpty();
    }

    [Test]
    public void Calcular_RepartoHoyYaRecepcionado_ApareceHechaConLaHora()
    {
        // Arrange
        var priegola = Proveedor(1, "Priegola", DiasSemana.Martes, pedido: DiasSemana.Viernes);
        var recibida = Martes.Date.AddHours(9).AddMinutes(15);
        var compra = new Compra { ProveedorId = 1, Fecha = recibida };

        // Act
        var agenda = Calcular([priegola], compras: [compra]);

        // Assert
        agenda.Tareas.Should().ContainSingle()
            .Which.Should().Match<TareaDia>(t => t.Tipo == TipoTarea.Recepcionar && t.Hecha && t.Momento == recibida);
    }

    [Test]
    public void Calcular_StockHechoYRepartoYaPasado_EstaAtrasado()
    {
        // Arrange: stock el viernes, reparte lunes y martes, el lunes no llegó
        var puchero = Proveedor(2, "Puchero", DiasSemana.Lunes | DiasSemana.Martes);

        // Act
        var agenda = Calcular([puchero], [Marca(2, Viernes)]);

        // Assert
        agenda.Tareas.Should().ContainSingle()
            .Which.Should().Match<TareaDia>(t => t.Tipo == TipoTarea.Atrasado && t.Momento == Viernes);
    }

    [Test]
    public void Calcular_StockHechoAyerYRepartoHoy_NoEstaAtrasado()
    {
        // Arrange
        var puchero = Proveedor(2, "Puchero", DiasSemana.Lunes | DiasSemana.Martes);

        // Act
        var agenda = Calcular([puchero], [Marca(2, Lunes)]);

        // Assert
        agenda.Tareas.Select(t => t.Tipo).Should().Equal(TipoTarea.Recepcionar);
    }

    [Test]
    public void Calcular_DiaDePedidoSinStockHecho_TocaHacerStock()
    {
        // Arrange
        var alcampo = Proveedor(3, "Alcampo", DiasSemana.Jueves, pedido: DiasSemana.Martes);

        // Act
        var agenda = Calcular([alcampo]);

        // Assert
        agenda.Tareas.Should().ContainSingle()
            .Which.Should().Match<TareaDia>(t => t.Tipo == TipoTarea.HacerStock && !t.Hecha);
    }

    [Test]
    public void Calcular_DiaDePedidoConStockHechoHoy_ApareceHecha()
    {
        // Arrange
        var alcampo = Proveedor(3, "Alcampo", DiasSemana.Jueves, pedido: DiasSemana.Martes);
        var hecho = Martes.Date.AddHours(9).AddMinutes(40);

        // Act
        var agenda = Calcular([alcampo], [Marca(3, hecho)]);

        // Assert
        agenda.Tareas.Should().ContainSingle()
            .Which.Should().Match<TareaDia>(t => t.Tipo == TipoTarea.HacerStock && t.Hecha && t.Momento == hecho);
        agenda.Hechas.Should().Be(1);
    }

    [Test]
    public void Calcular_SinDiasDePedido_ElStockTocaLaVisperaDelReparto()
    {
        // Arrange: reparte el miércoles y no tiene días de pedido
        var makro = Proveedor(4, "Makro", DiasSemana.Miercoles);

        // Act
        var agenda = Calcular([makro]);

        // Assert
        agenda.Tareas.Select(t => t.Tipo).Should().Equal(TipoTarea.HacerStock);
    }

    [Test]
    public void DiasDePedido_RepartoEnLunes_LaVisperaEsElDomingo()
    {
        // Act
        var dias = CalculadoraAgenda.DiasDePedido(Proveedor(1, "Puchero", DiasSemana.Lunes | DiasSemana.Jueves));

        // Assert
        dias.Should().Be(DiasSemana.Domingo | DiasSemana.Miercoles);
    }

    [Test]
    public void Calcular_ProveedorSinDias_NoGeneraNada()
    {
        // Act
        var agenda = Calcular([Proveedor(1, "Sin datos", DiasSemana.Ninguno)]);

        // Assert
        agenda.Tareas.Should().BeEmpty();
        agenda.Proximos.Should().BeEmpty();
    }

    [Test]
    public void Calcular_ProductosACero_UnaTareaConSusNombresDeLaAaLaZ()
    {
        // Arrange
        var productos = new[]
        {
            new Producto { Nombre = "Vasos 8 oz", StockActual = 0, StockMaximo = 10 },
            new Producto { Nombre = "Azúcar moreno", StockActual = 0, StockMaximo = 4 },
            new Producto { Nombre = "Leche", StockActual = 3, StockMaximo = 12 },
            new Producto { Nombre = "Sin máximo", StockActual = 0, StockMaximo = 0 },
        };

        // Act
        var agenda = Calcular([], productos: productos);

        // Assert
        agenda.Tareas.Should().ContainSingle()
            .Which.Productos.Should().Equal("Azúcar moreno", "Vasos 8 oz");
    }

    [Test]
    public void Calcular_OrdenaPendientesAntesQueHechasYLoAtrasadoPrimero()
    {
        // Arrange
        var proveedores = new[]
        {
            Proveedor(1, "Alcampo", DiasSemana.Jueves, pedido: DiasSemana.Martes),
            Proveedor(2, "Makro", DiasSemana.Martes, pedido: DiasSemana.Martes),
            Proveedor(3, "Puchero", DiasSemana.Lunes),
        };
        var marcas = new[] { Marca(2, Martes.Date.AddHours(9)), Marca(3, Viernes) };

        // Act
        var agenda = Calcular(proveedores, marcas, productos: [new Producto { Nombre = "Leche", StockMaximo = 5 }]);

        // Assert
        agenda.Tareas.Select(t => (t.Tipo, t.Hecha)).Should().Equal(
            (TipoTarea.Atrasado, false),
            (TipoTarea.Recepcionar, false),
            (TipoTarea.HacerStock, false),
            (TipoTarea.Agotados, false),
            (TipoTarea.HacerStock, true));
    }

    [Test]
    public void Calcular_Proximos_AvisaDeLosTresDiasSiguientes()
    {
        // Arrange: Alcampo pide el miércoles y reparte el jueves; Puchero reparte el lunes (fuera de los 3 días)
        var proveedores = new[]
        {
            Proveedor(1, "Alcampo", DiasSemana.Jueves, pedido: DiasSemana.Miercoles),
            Proveedor(2, "Puchero", DiasSemana.Lunes, pedido: DiasSemana.Lunes),
        };

        // Act
        var agenda = Calcular(proveedores);

        // Assert
        var miercoles = DateOnly.FromDateTime(Martes).AddDays(1);
        agenda.Proximos.Should().Equal(
            new AvisoProximo(miercoles, TipoAviso.Pedir, 1, "Alcampo"),
            new AvisoProximo(miercoles.AddDays(1), TipoAviso.Llega, 1, "Alcampo"));
    }

    [Test]
    public void Calcular_MarcaDelGrupoSinProveedor_NoGeneraNada()
    {
        // Act
        var agenda = Calcular([], [Marca(StockRealizado.SinProveedor, Viernes)]);

        // Assert
        agenda.Tareas.Should().BeEmpty();
    }
}
