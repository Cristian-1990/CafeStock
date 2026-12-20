using CafeStock.Back.Errors.Compras;
using CafeStock.Back.Models;
using CafeStock.Back.Repositories.Compras.EfCore;
using CafeStock.Back.Repositories.Productos.EfCore;
using CafeStock.Back.Repositories.Proveedores.EfCore;
using FluentAssertions;

namespace CafeStock.Tests.Repositories;

[TestFixture]
public class ComprasEfRepositoryTest
{
    private string _dbPath;
    private string _connectionString;
    private ComprasEfRepository _repository;
    private ProductosEfRepository _productoRepository;
    private ProveedoresEfRepository _proveedorRepository;

    [SetUp]
    public void Setup()
    {
        // Base de datos temporal única por test
        _dbPath = Path.Combine(Path.GetTempPath(), $"cafestock_test_{Guid.NewGuid()}.db");
        _connectionString = $"Data Source={_dbPath}";
        _repository = new ComprasEfRepository(_connectionString);
        _productoRepository = new ProductosEfRepository(_connectionString);
        _proveedorRepository = new ProveedoresEfRepository(_connectionString);
    }

    [TearDown]
    public void TearDown()
    {
        // Fuerza a SQLite a soltar el archivo antes de borrarlo
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    [Test]
    public async Task CreateAsync_GuardaCompraConSusLineas()
    {
        // Arrange
        var proveedor = await _proveedorRepository.CreateAsync(new Proveedor { Nombre = "Alcampo" });
        var producto = await _productoRepository.CreateAsync(
            new Producto { Nombre = "Café", StockActual = 2, StockMaximo = 5, ProveedorId = proveedor.Value.Id });

        var compra = new Compra
        {
            ProveedorId = proveedor.Value.Id,
            Fecha = DateTime.Now,
            Lineas = [new LineaCompra { ProductoId = producto.Value.Id, Cantidad = 3, PrecioUnitario = 4.5m }]
        };

        // Act
        var resultado = await _repository.CreateAsync(compra);

        // Assert
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Id.Should().BeGreaterThan(0);
        resultado.Value.Lineas.Should().ContainSingle();
        resultado.Value.Lineas.Single().Cantidad.Should().Be(3);
        resultado.Value.Lineas.Single().PrecioUnitario.Should().Be(4.5m);
    }

    [Test]
    public async Task RecepcionarAsync_SumaElStockYGuardaLaCompraConElExcedente()
    {
        // Arrange: faltan 3 (2 de 5) y llegan 4
        var producto = await _productoRepository.CreateAsync(
            new Producto { Nombre = "Leche entera", StockActual = 2, StockMaximo = 5 });
        var compra = new Compra
        {
            Fecha = DateTime.Now,
            Lineas = [new LineaCompra { ProductoId = producto.Value.Id, Cantidad = 4, PrecioUnitario = 1.10m }]
        };

        // Act
        var resultado = await _repository.RecepcionarAsync(compra);

        // Assert
        resultado.IsSuccess.Should().BeTrue();
        (await _productoRepository.GetByIdAsync(producto.Value.Id)).Value.StockActual.Should().Be(6);
        var linea = (await _repository.GetAllAsync()).Single().Lineas.Single();
        linea.StockResultanteTrasRecepcion.Should().Be(6);
        linea.StockMaximoEnMomento.Should().Be(5);
    }

    [Test]
    public async Task RecepcionarAsync_UnProductoYaNoExiste_NoSumaStockNiGuardaLaCompra()
    {
        // Arrange: la primera línea es válida, la segunda apunta a un producto que no existe
        var producto = await _productoRepository.CreateAsync(
            new Producto { Nombre = "Leche entera", StockActual = 2, StockMaximo = 5 });
        var compra = new Compra
        {
            Fecha = DateTime.Now,
            Lineas =
            [
                new LineaCompra { ProductoId = producto.Value.Id, Cantidad = 3, PrecioUnitario = 1.10m },
                new LineaCompra { ProductoId = 9999, Cantidad = 1, PrecioUnitario = 2m }
            ]
        };

        // Act
        var resultado = await _repository.RecepcionarAsync(compra);

        // Assert: nada a medias, ni stock sumado ni compra guardada
        resultado.IsFailure.Should().BeTrue();
        resultado.Error.Should().BeOfType<CompraError.ProductoNoEncontrado>();
        (await _productoRepository.GetByIdAsync(producto.Value.Id)).Value.StockActual.Should().Be(2);
        (await _repository.GetAllAsync()).Should().BeEmpty();
    }

    [Test]
    public async Task RecepcionarAsync_ConVentasALaVez_NoPierdeNingunMovimiento()
    {
        // Arrange: 20 de stock; a la vez llegan 10 y se venden 5 cafés desde otras tablets
        var producto = await _productoRepository.CreateAsync(
            new Producto { Nombre = "Brasil 250 g", StockActual = 20, StockMaximo = 40 });
        var compra = new Compra
        {
            Fecha = DateTime.Now,
            Lineas = [new LineaCompra { ProductoId = producto.Value.Id, Cantidad = 10, PrecioUnitario = 6m }]
        };

        // Act
        var tareas = Enumerable.Range(0, 5)
            .Select(_ => (Task)_productoRepository.AjustarStockActualAsync(producto.Value.Id, -1))
            .Append(_repository.RecepcionarAsync(compra))
            .ToList();
        await Task.WhenAll(tareas);

        // Assert: 20 + 10 - 5
        (await _productoRepository.GetByIdAsync(producto.Value.Id)).Value.StockActual.Should().Be(25);
    }

    [Test]
    public async Task CreateAsync_SinProveedor_GuardaConProveedorIdNulo()
    {
        // Arrange
        var producto = await _productoRepository.CreateAsync(
            new Producto { Nombre = "Vasos de cartón", StockActual = 20, StockMaximo = 100 });

        var compra = new Compra
        {
            ProveedorId = null,
            Fecha = DateTime.Now,
            Lineas = [new LineaCompra { ProductoId = producto.Value.Id, Cantidad = 80, PrecioUnitario = 0.05m }]
        };

        // Act
        var resultado = await _repository.CreateAsync(compra);

        // Assert
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.ProveedorId.Should().BeNull();
    }

    [Test]
    public async Task ActualizarPrecioLineaAsync_ModificaSoloEsaLinea()
    {
        // Arrange: dos líneas en la misma compra, para comprobar que solo se toca una
        var producto1 = await _productoRepository.CreateAsync(new Producto { Nombre = "Café", StockActual = 2, StockMaximo = 5 });
        var producto2 = await _productoRepository.CreateAsync(new Producto { Nombre = "Azúcar", StockActual = 2, StockMaximo = 5 });
        var creada = await _repository.CreateAsync(new Compra
        {
            Fecha = DateTime.Now,
            Lineas =
            [
                new LineaCompra { ProductoId = producto1.Value.Id, Cantidad = 3, PrecioUnitario = 4.5m },
                new LineaCompra { ProductoId = producto2.Value.Id, Cantidad = 1, PrecioUnitario = 1.2m }
            ]
        });
        var lineaAEditar = creada.Value.Lineas.First(l => l.ProductoId == producto1.Value.Id);

        // Act
        var resultado = await _repository.ActualizarPrecioLineaAsync(lineaAEditar.Id, 5.0m);

        // Assert: la línea editada cambia, la otra queda intacta
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.PrecioUnitario.Should().Be(5.0m);
        resultado.Value.Cantidad.Should().Be(3);
        resultado.Value.ProductoId.Should().Be(producto1.Value.Id);

        var compras = await _repository.GetAllAsync();
        var lineaIntacta = compras.Single().Lineas.Single(l => l.ProductoId == producto2.Value.Id);
        lineaIntacta.PrecioUnitario.Should().Be(1.2m);
    }

    [Test]
    public async Task ActualizarPrecioLineaAsync_LineaNoExiste_DevuelveFailure()
    {
        // Act
        var resultado = await _repository.ActualizarPrecioLineaAsync(999, 5.0m);

        // Assert
        resultado.IsFailure.Should().BeTrue();
    }

    [Test]
    public async Task ActualizarCantidadLineaAsync_ModificaSoloEsaLinea()
    {
        // Arrange: dos líneas en la misma compra, para comprobar que solo se toca una
        var producto1 = await _productoRepository.CreateAsync(new Producto { Nombre = "Café", StockActual = 2, StockMaximo = 5 });
        var producto2 = await _productoRepository.CreateAsync(new Producto { Nombre = "Azúcar", StockActual = 2, StockMaximo = 5 });
        var creada = await _repository.CreateAsync(new Compra
        {
            Fecha = DateTime.Now,
            Lineas =
            [
                new LineaCompra { ProductoId = producto1.Value.Id, Cantidad = 3, PrecioUnitario = 4.5m },
                new LineaCompra { ProductoId = producto2.Value.Id, Cantidad = 1, PrecioUnitario = 1.2m }
            ]
        });
        var lineaAEditar = creada.Value.Lineas.First(l => l.ProductoId == producto1.Value.Id);

        // Act
        var resultado = await _repository.ActualizarCantidadLineaAsync(lineaAEditar.Id, 6);

        // Assert: la línea editada cambia, la otra queda intacta
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Cantidad.Should().Be(6);
        resultado.Value.PrecioUnitario.Should().Be(4.5m);
        resultado.Value.ProductoId.Should().Be(producto1.Value.Id);

        var compras = await _repository.GetAllAsync();
        var lineaIntacta = compras.Single().Lineas.Single(l => l.ProductoId == producto2.Value.Id);
        lineaIntacta.Cantidad.Should().Be(1);
    }

    [Test]
    public async Task ActualizarCantidadLineaAsync_LineaNoExiste_DevuelveFailure()
    {
        // Act
        var resultado = await _repository.ActualizarCantidadLineaAsync(999, 6);

        // Assert
        resultado.IsFailure.Should().BeTrue();
    }

    [Test]
    public async Task CreateAsync_SinLineasConImporteExcepcional_SeGuardaComoCompraExcepcionalPura()
    {
        // Arrange: un molde, un cubo de basura... sin ningún Producto asociado
        var alcampo = await _proveedorRepository.CreateAsync(new Proveedor { Nombre = "Alcampo", EsSupermercadoGenerico = true });
        var compra = new Compra
        {
            ProveedorId = alcampo.Value.Id,
            Fecha = DateTime.Now,
            Lineas = [],
            DescripcionComprasExcepcionales = "Molde, cubo de basura, cuchillo",
            ImporteComprasExcepcionales = 23.40m
        };

        // Act
        var resultado = await _repository.CreateAsync(compra);

        // Assert
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Lineas.Should().BeEmpty();
        resultado.Value.DescripcionComprasExcepcionales.Should().Be("Molde, cubo de basura, cuchillo");
        resultado.Value.ImporteComprasExcepcionales.Should().Be(23.40m);
    }

    [Test]
    public async Task ActualizarComprasExcepcionalesAsync_ModificaSoloEsosCampos()
    {
        // Arrange: una compra normal con líneas, sin compra excepcional todavía
        var proveedor = await _proveedorRepository.CreateAsync(new Proveedor { Nombre = "Alcampo" });
        var producto = await _productoRepository.CreateAsync(
            new Producto { Nombre = "Café", StockActual = 2, StockMaximo = 5, ProveedorId = proveedor.Value.Id });
        var creada = await _repository.CreateAsync(new Compra
        {
            ProveedorId = proveedor.Value.Id,
            Fecha = DateTime.Now,
            Lineas = [new LineaCompra { ProductoId = producto.Value.Id, Cantidad = 3, PrecioUnitario = 4.5m }]
        });

        // Act: se añade a posteriori (p.ej. se olvidó anotarlo al recepcionar)
        var resultado = await _repository.ActualizarComprasExcepcionalesAsync(creada.Value.Id, "Un cubo de basura", 8.0m);

        // Assert: los nuevos campos cambian, las líneas quedan intactas
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.DescripcionComprasExcepcionales.Should().Be("Un cubo de basura");
        resultado.Value.ImporteComprasExcepcionales.Should().Be(8.0m);
        resultado.Value.Lineas.Should().HaveCount(1);
        resultado.Value.Lineas[0].Cantidad.Should().Be(3);
    }

    [Test]
    public async Task ActualizarComprasExcepcionalesAsync_CompraNoExiste_DevuelveFailure()
    {
        // Act
        var resultado = await _repository.ActualizarComprasExcepcionalesAsync(999, "Algo", 5.0m);

        // Assert
        resultado.IsFailure.Should().BeTrue();
    }

    [Test]
    public async Task GetAllAsync_DevuelveLasComprasConSusLineas()
    {
        // Arrange
        var producto = await _productoRepository.CreateAsync(
            new Producto { Nombre = "Café", StockActual = 2, StockMaximo = 5 });
        await _repository.CreateAsync(new Compra
        {
            Fecha = DateTime.Now,
            Lineas = [new LineaCompra { ProductoId = producto.Value.Id, Cantidad = 3, PrecioUnitario = 4.5m }]
        });

        // Act
        var compras = await _repository.GetAllAsync();

        // Assert
        compras.Should().ContainSingle();
        compras.Single().Lineas.Should().ContainSingle();
    }
}
