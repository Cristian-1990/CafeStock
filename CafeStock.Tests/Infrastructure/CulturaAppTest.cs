using System.Globalization;
using CafeStock.Back.Infrastructure;
using FluentAssertions;

namespace CafeStock.Tests.Infrastructure;

[TestFixture]
public class CulturaAppTest
{
    [Test]
    public void Crear_FormateaImportesConComaDecimalYPuntoDeMillares()
    {
        // Arrange
        var cultura = CulturaApp.Crear();

        // Act
        var importe = 1234.5m.ToString("N2", cultura);
        var precio = 12.5m.ToString("F2", cultura);

        // Assert
        importe.Should().Be("1.234,50");
        precio.Should().Be("12,50");
    }

    [Test]
    public void CrearRespaldo_SinIcu_MantieneElFormatoEspanolDeNumeros()
    {
        // Arrange: la cultura que se usa en la Pi si no hay librería de globalización
        var cultura = CulturaApp.CrearRespaldo();

        // Act
        var importe = 1234.5m.ToString("N2", cultura);
        var leido = decimal.Parse("3,75", cultura);

        // Assert
        importe.Should().Be("1.234,50");
        leido.Should().Be(3.75m);
        cultura.IsReadOnly.Should().BeTrue();
    }

    [Test]
    public void AplicarPorDefecto_FijaLaCulturaDeLosHilosNuevos()
    {
        // Arrange
        var anterior = (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture,
            CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            // Act
            CulturaApp.AplicarPorDefecto();
            var enOtroHilo = Task.Run(() => 0.5m.ToString("F2")).Result;

            // Assert
            enOtroHilo.Should().Be("0,50");
        }
        finally
        {
            (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture,
                CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = anterior;
        }
    }
}
