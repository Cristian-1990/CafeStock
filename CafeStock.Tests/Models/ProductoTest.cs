using CafeStock.Back.Models;
using FluentAssertions;

namespace CafeStock.Tests.Models;

[TestFixture]
public class ProductoTest
{
    [TestCase(null, false)]
    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(30, true)]
    public void VieneEnPack_SoloConMasDeUnaUnidadPorPack(int? unidadesPorPack, bool esperado)
    {
        // Arrange
        var producto = new Producto { Nombre = "Atún", UnidadesPorPack = unidadesPorPack };

        // Act
        var vieneEnPack = producto.VieneEnPack;

        // Assert
        vieneEnPack.Should().Be(esperado);
    }
}
