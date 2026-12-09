using FluentAssertions;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using ProductosWeb.Shared.Dtos;
using ProductosWeb.Shared.Models.Enums;
using ProductosWeb.Shared.Services.Cart;
using ProductosWeb.Test.TestDoubles;

namespace ProductosWeb.Test.Services;

/// <summary>
/// Tests del carrito sobre la sesión.
/// Cada test parte de una sesión vacía; el accessor apunta a un HttpContext de mentira
/// con esa sesión, que es exactamente lo que el middleware de sesión monta en cada
/// petición real. Se comprueba también que lo guardado en una petición sigue ahí en
/// la siguiente, que es la promesa de la sesión.
/// </summary>
[TestFixture]
public class CartServiceTests
{
    private FakeSession _sesion = null!;
    private HttpContextAccessor _accessor = null!;
    private CartService _carrito = null!;

    [SetUp]
    public void SetUp()
    {
        _sesion = new FakeSession();
        _accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { Session = _sesion }
        };
        _carrito = new CartService(_accessor);
    }

    /// <summary>
    /// Fórmula un producto para partir de él en los tests de alta.
    /// </summary>
    /// <returns>Producto en formato DTO.</returns>
    private static ProductDto Producto(long id = 1, decimal precio = 89.90m) =>
        new(id, "Auriculares Sonora Air", "Sonido cancelador de ruido.", precio, 10, 2026,
            ProductCategory.Smartphones, false, "/images/producto-sin-imagen.svg", true);

    [Test]
    public void GetLines_SesionVacia_DevuelveListaVacia()
    {
        // Act
        var lineas = _carrito.GetLines();

        // Assert: la primera visita no tiene nada escrito.
        lineas.Should().BeEmpty();
        _carrito.TotalUnits.Should().Be(0);
    }

    [Test]
    public void Add_ProductoNuevo_AnadeUnaLineaDeUnaUnidad()
    {
        // Act
        var linea = _carrito.Add(Producto());

        // Assert
        linea.Cantidad.Should().Be(1);
        _carrito.GetLines().Should().ContainSingle()
            .Which.ProductoId.Should().Be(1);
        _carrito.TotalUnits.Should().Be(1);
    }

    [Test]
    public void Add_MismoProductoDosVeces_SubeLaCantidadSinRepetirLinea()
    {
        // Arrange
        _carrito.Add(Producto());

        // Act
        _carrito.Add(Producto());

        // Assert
        _carrito.GetLines().Should().ContainSingle().Which.Cantidad.Should().Be(2);
        _carrito.TotalUnits.Should().Be(2);
    }

    [Test]
    public void Add_DosProductosDistintos_DosLineasYLaSumaDeUnidades()
    {
        // Act
        _carrito.Add(Producto(id: 1));
        _carrito.Add(Producto(id: 3, precio: 12.50m));

        // Assert
        _carrito.GetLines().Should().HaveCount(2);
        _carrito.TotalUnits.Should().Be(2);
    }

    [Test]
    public void Remove_ProductoEnElCarrito_DevuelveTrueYQuitaLaLinea()
    {
        // Arrange
        _carrito.Add(Producto());

        // Act
        var quitada = _carrito.Remove(1);

        // Assert
        quitada.Should().BeTrue();
        _carrito.GetLines().Should().BeEmpty();
    }

    [Test]
    public void Remove_ProductoQueNoEstaba_DevuelveFalse()
    {
        // Act
        var quitada = _carrito.Remove(99);

        // Assert
        quitada.Should().BeFalse();
    }

    [Test]
    public void Clear_DejaElCarritoVacio()
    {
        // Arrange
        _carrito.Add(Producto(id: 1));
        _carrito.Add(Producto(id: 3));

        // Act
        _carrito.Clear();

        // Assert
        _carrito.GetLines().Should().BeEmpty();
        _carrito.TotalUnits.Should().Be(0);
    }

    [Test]
    public void GetLines_OtraPeticionConLaMismaSesion_SigueAhi()
    {
        // Arrange: la primera petición llena el carrito.
        _carrito.Add(Producto());

        // Act: otra petición del mismo visitante monta otro servicio sobre la misma sesión.
        var siguientePeticion = new CartService(_accessor);

        // Assert: el carrito sobrevive a la navegación.
        siguientePeticion.GetLines().Should().ContainSingle()
            .Which.ProductoId.Should().Be(1);
    }

    [Test]
    public void GetLines_SinHttpContext_LanzaExcepcionConMensajeClaro()
    {
        // Arrange: el servicio solo existe dentro de una petición. HttpContextAccessor
        // guarda el valor en un AsyncLocal estático, así que si otro test dejó un
        // contexto puesto en esta misma cadena de ejecución, hay que vaciarlo a mano.
        var accesor = new HttpContextAccessor { HttpContext = null };
        var suelto = new CartService(accesor);

        // Act
        var accion = () => suelto.GetLines();

        // Assert
        accion.Should().Throw<InvalidOperationException>()
            .WithMessage("*HttpContext*");
    }
}
