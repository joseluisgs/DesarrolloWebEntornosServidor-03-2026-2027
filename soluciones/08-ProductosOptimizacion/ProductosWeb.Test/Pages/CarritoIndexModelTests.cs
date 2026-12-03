using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Moq;
using NUnit.Framework;
using ProductosWeb.RazorPages.Pages.Carrito;
using ProductosWeb.Shared.Dtos;
using ProductosWeb.Shared.Models.Enums;
using ProductosWeb.Shared.Services;
using ProductosWeb.Shared.Services.Cart;
using ProductosWeb.Test.TestDoubles;

namespace ProductosWeb.Test.Pages;

/// <summary>
/// Tests del PageModel del carrito.
/// Son el gemelo de los del controlador MVC: mismos handlers, mismo comportamiento,
/// sobre el mismo carrito real con una sesión en memoria.
/// </summary>
[TestFixture]
public class CarritoIndexModelTests
{
    private Mock<IProductService> _servicio = null!;
    private FakeSession _sesion = null!;
    private CartService _carrito = null!;
    private IndexModel _pagina = null!;

    [SetUp]
    public void SetUp()
    {
        _servicio = new Mock<IProductService>();
        _sesion = new FakeSession();
        _carrito = new CartService(new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { Session = _sesion }
        });

        _pagina = new IndexModel(_carrito, _servicio.Object);
        Preparar(_pagina, _sesion);
    }

    /// <summary>
    /// Monta el entorno mínimo que un PageModel necesita para devolver vistas, escribir
    /// TempData y tocar la sesión. PageModel.ViewData es de solo lectura (es
    /// PageContext.ViewData), por eso se asigna el contexto entero.
    /// </summary>
    /// <param name="pagina">PageModel a preparar.</param>
    /// <param name="sesion">Sesión que recibirán las peticiones de esta página.</param>
    private static void Preparar(PageModel pagina, ISession sesion)
    {
        var http = new DefaultHttpContext { Session = sesion };

        var contexto = new PageContext(new ActionContext(
            http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary()));

        contexto.ViewData = new ViewDataDictionary(
            new EmptyModelMetadataProvider(), new ModelStateDictionary());

        pagina.PageContext = contexto;
        pagina.TempData = new TempDataDictionary(
            new DefaultHttpContext(), new Mock<ITempDataProvider>().Object);
    }

    /// <summary>
    /// DTO del producto que devuelve el catálogo en los tests de alta.
    /// </summary>
    /// <returns>Producto en formato DTO.</returns>
    private static ProductDto Producto() =>
        new(1, "Auriculares Sonora Air", "Sonido cancelador de ruido.", 89.90m, 10, 2026,
            ProductCategory.Smartphones, false, "/images/producto-sin-imagen.svg", true);

    [Test]
    public async Task OnPostAnadir_ProductoExistente_RedirigeConElAviso()
    {
        // Arrange
        _servicio.Setup(s => s.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Producto());

        // Act
        var resultado = await _pagina.OnPostAnadirAsync(1);

        // Assert: el mismo PRG que en MVC.
        resultado.Should().BeOfType<RedirectToPageResult>();
        _pagina.TempData["Exito"].Should().Be("\"Auriculares Sonora Air\" se ha añadido al carrito");
        _carrito.GetLines().Should().ContainSingle().Which.Cantidad.Should().Be(1);
    }

    [Test]
    public void OnGet_PintaLasLineasQueHayEnLaSesion()
    {
        // Arrange
        _carrito.Add(Producto());

        // Act
        _pagina.OnGet();

        // Assert
        _pagina.Lineas.Should().ContainSingle().Which.ProductoId.Should().Be(1);
    }
}
