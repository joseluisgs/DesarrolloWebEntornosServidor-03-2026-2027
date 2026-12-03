using FluentAssertions;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using ProductosWeb.Shared.Extensions;

namespace ProductosWeb.Test.Extensions;

/// <summary>
/// Tests de la preferencia de vista del catálogo.
/// La cookie la escribe el servidor y aquí se comprueba lo que pasa al leerla:
/// lo que no escribió el servidor no llega a la vista.
/// </summary>
[TestFixture]
public class ViewPreferenceTests
{
    [Test]
    public void Read_SinCookie_DevuelveElModoPorDefecto()
    {
        // Arrange
        var contexto = new DefaultHttpContext();

        // Act
        var modo = ViewPreference.Read(contexto.Request);

        // Assert
        modo.Should().Be(ViewPreference.Default);
        modo.Should().Be("tabla");
    }

    [Test]
    public void Read_CookieConValorValido_DevuelveEseValor()
    {
        // Arrange: así viaja la cookie cuando alguien pidió la vista de fichas.
        var contexto = new DefaultHttpContext();
        contexto.Request.Headers.Cookie = "preferencia_vista=fichas";

        // Act
        var modo = ViewPreference.Read(contexto.Request);

        // Assert
        modo.Should().Be("fichas");
    }

    [Test]
    public void Read_CookieConValorQueNoEscribioElServidor_DevuelveElModoPorDefecto()
    {
        // Arrange: una cookie manipulada no debe llegar a la vista.
        var contexto = new DefaultHttpContext();
        contexto.Request.Headers.Cookie = "preferencia_vista=hexagonos";

        // Act
        var modo = ViewPreference.Read(contexto.Request);

        // Assert
        modo.Should().Be(ViewPreference.Default);
    }
}
