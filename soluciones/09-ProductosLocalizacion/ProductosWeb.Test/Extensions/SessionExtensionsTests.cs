using FluentAssertions;
using NUnit.Framework;
using ProductosWeb.Shared.Extensions;
using ProductosWeb.Shared.Models.Cart;
using ProductosWeb.Test.TestDoubles;

namespace ProductosWeb.Test.Extensions;

/// <summary>
/// Tests de la sesión como almacén de objetos completos.
/// La sesión solo guarda cadenas: estos métodos son los que convierten una lista
/// entera en un texto y vuelta, que es como se guarda el carrito.
/// </summary>
[TestFixture]
public class SessionExtensionsTests
{
    [Test]
    public void SetJsonYGetJson_GuardanYRecuperanLaListaEntera()
    {
        // Arrange
        var sesion = new FakeSession();
        var lineas = new List<CartLine>
        {
            new(1, "Auriculares Sonora Air", 89.90m, 2),
            new(3, "Cable USB-C reforzado", 12.50m, 1)
        };

        // Act
        sesion.SetJson("Carrito", lineas);
        var recuperado = sesion.GetJson<List<CartLine>>("Carrito");

        // Assert: un solo objeto, un solo paso de ida y vuelta.
        recuperado.Should().BeEquivalentTo(lineas);
    }

    [Test]
    public void GetJson_ClaveSinEscribir_DevuelveElDefaultDelTipo()
    {
        // Arrange: la primera visita de cualquier visitante no tiene nada escrito.
        var sesion = new FakeSession();

        // Act
        var recuperado = sesion.GetJson<List<CartLine>>("Carrito");

        // Assert: default del tipo, es decir null, no una excepción.
        recuperado.Should().BeNull();
    }
}
