using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using NUnit.Framework;
using ProductosWeb.Mvc.Controllers;
using ProductosWeb.Shared.Dtos;
using ProductosWeb.Shared.Models.Enums;
using ProductosWeb.Shared.Services;
using ProductosWeb.Shared.Services.Cart;
using ProductosWeb.Test.TestDoubles;

namespace ProductosWeb.Test.Controllers;

/// <summary>
/// Tests del controlador del carrito.
/// El carrito es real (sobre una sesión en memoria), no un mock: lo que se comprueba
/// es que la acción lo llena con el producto del catálogo y que los POST cierran con
/// Post-Redirect-Get dejando el aviso en TempData.
/// </summary>
[TestFixture]
public class CarritoControllerTests
{
    private Mock<IProductService> _servicio = null!;
    private FakeSession _sesion = null!;
    private CartService _carrito = null!;
    private CarritoController _controlador = null!;

    [SetUp]
    public void SetUp()
    {
        _servicio = new Mock<IProductService>();
        _sesion = new FakeSession();

        var http = new DefaultHttpContext { Session = _sesion };
        _carrito = new CartService(new HttpContextAccessor { HttpContext = http });

        _controlador = new CarritoController(_carrito, _servicio.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };

        // TempData necesita un proveedor; con uno simulado basta para leer y escribir mensajes.
        _controlador.TempData = new TempDataDictionary(
            new DefaultHttpContext(), new Mock<ITempDataProvider>().Object);
    }

    [TearDown]
    public void TearDown() => _controlador?.Dispose();

    /// <summary>
    /// DTO del producto que devuelve el catálogo en los tests de alta.
    /// </summary>
    /// <returns>Producto en formato DTO.</returns>
    private static ProductDto Producto() =>
        new(1, "Auriculares Sonora Air", "Sonido cancelador de ruido.", 89.90m, 10, 2026,
            ProductCategory.Smartphones, false, "/images/producto-sin-imagen.svg", true);

    [Test]
    public async Task Anadir_ProductoExistente_RedirigeAlCarritoConElAviso()
    {
        // Arrange
        _servicio.Setup(s => s.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Producto());

        // Act
        var resultado = await _controlador.Anadir(1);

        // Assert: PRG al carrito, aviso en TempData y la línea en la sesión.
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(nameof(CarritoController.Index));
        redirect.ControllerName.Should().BeNull("es el mismo controlador: no hace falta nombrarlo");
        _controlador.TempData["Exito"].Should().Be("\"Auriculares Sonora Air\" se ha añadido al carrito");
        _carrito.GetLines().Should().ContainSingle().Which.Cantidad.Should().Be(1);
    }

    [Test]
    public async Task Anadir_ProductoInexistente_RedirigeAlCatalogoSinTocarElCarrito()
    {
        // Arrange
        _servicio.Setup(s => s.GetByIdAsync(404, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProductDto?)null);

        // Act
        var resultado = await _controlador.Anadir(404);

        // Assert: redirige al catálogo de Productos con el aviso y el carrito intacto.
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ControllerName.Should().Be("Productos");
        _controlador.TempData["Error"].Should().NotBeNull();
        _carrito.GetLines().Should().BeEmpty();
    }

    [Test]
    public void Quitar_ProductoEnElCarrito_RedirigeConElAvisoYQuitaLaLinea()
    {
        // Arrange
        _carrito.Add(Producto());

        // Act
        var resultado = _controlador.Quitar(1);

        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>();
        _controlador.TempData["Exito"].Should().Be("Producto retirado del carrito");
        _carrito.GetLines().Should().BeEmpty();
    }

    [Test]
    public void Vaciar_DejaElCarritoVacioConElAviso()
    {
        // Arrange
        _carrito.Add(Producto());

        // Act
        var resultado = _controlador.Vaciar();

        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>();
        _controlador.TempData["Exito"].Should().Be("Carrito vaciado");
        _carrito.GetLines().Should().BeEmpty();
    }
}
