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

    [TestCase(null, 6, "6")]
    [TestCase(1, 6, "6")]
    [TestCase(3, 6, "2 packs (6 unidades)")]
    [TestCase(6, 6, "1 pack (6 unidades)")]
    [TestCase(3, 5, "5 unidades (viene en packs de 3)")]
    [TestCase(3, 1, "1 unidad (viene en packs de 3)")]
    [TestCase(3, 0, "0 unidades (viene en packs de 3)")]
    public void CantidadAComprarTexto_DiceSiSonPacksOUnidades(int? unidadesPorPack, int faltan, string esperado)
    {
        // Arrange
        var producto = new Producto { StockMaximo = faltan, UnidadesPorPack = unidadesPorPack };

        // Act
        var texto = producto.CantidadAComprarTexto;

        // Assert
        texto.Should().Be(esperado);
    }
}
