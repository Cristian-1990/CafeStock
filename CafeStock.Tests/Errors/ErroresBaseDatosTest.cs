using CafeStock.Back.Errors.Common;
using CafeStock.Back.Errors.Compras;
using CafeStock.Back.Errors.HojasCafe;
using CafeStock.Back.Errors.Presupuestos;
using CafeStock.Back.Errors.Productos;
using CafeStock.Back.Errors.Proveedores;
using CafeStock.Back.Errors.RegistrosCafe;
using CafeStock.Back.Errors.SnapshotsInventario;
using CafeStock.Back.Errors.StocksRealizados;
using FluentAssertions;

namespace CafeStock.Tests.Errors;

[TestFixture]
public class ErroresBaseDatosTest
{
    private const string Detalle = "SQLite Error 19: 'FOREIGN KEY constraint failed'.";

    private static IEnumerable<TestCaseData> ErroresDeBaseDeDatos()
    {
        yield return new TestCaseData(CompraErrors.DatabaseError(Detalle)).SetName("Compra");
        yield return new TestCaseData(HojaCafeErrors.DatabaseError(Detalle)).SetName("HojaCafe");
        yield return new TestCaseData(PresupuestoErrors.DatabaseError(Detalle)).SetName("Presupuesto");
        yield return new TestCaseData(ProductoErrors.DatabaseError(Detalle)).SetName("Producto");
        yield return new TestCaseData(ProveedorErrors.DatabaseError(Detalle)).SetName("Proveedor");
        yield return new TestCaseData(RegistroCafeErrors.DatabaseError(Detalle)).SetName("RegistroCafe");
        yield return new TestCaseData(SnapshotInventarioErrors.DatabaseError(Detalle)).SetName("SnapshotInventario");
        yield return new TestCaseData(StockRealizadoErrors.DatabaseError(Detalle)).SetName("StockRealizado");
    }

    [TestCaseSource(nameof(ErroresDeBaseDeDatos))]
    public void DatabaseError_ElMensajeParaElUsuarioNoIncluyeElDetalleTecnico(DomainError error)
    {
        // Act
        var mensaje = error.Message;

        // Assert
        mensaje.Should().Be(MensajesError.BaseDeDatos);
        mensaje.Should().NotContain("SQLite");
    }

    [Test]
    public void DatabaseError_ConservaElDetalleParaDepurar()
    {
        // Act
        var error = (ProductoError.DatabaseError)ProductoErrors.DatabaseError(Detalle);

        // Assert
        error.Details.Should().Be(Detalle);
    }
}
