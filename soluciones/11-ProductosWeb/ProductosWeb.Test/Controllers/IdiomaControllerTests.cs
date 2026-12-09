using System.Globalization;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ProductosWeb.Mvc.Controllers;

namespace ProductosWeb.Test.Controllers;

/// <summary>
/// Tests del conmutador de idioma de la visión MVC.
/// El conmutador no pinta nada: valida el idioma pedido contra las culturas soportadas,
/// escribe la cookie de cultura y redirige a la raíz. La cookie es lo que hace que la
/// elección sobreviva a la siguiente petición, que ya no traerá ni query ni cabecera.
/// </summary>
[TestFixture]
public class IdiomaControllerTests
{
    private IdiomaController _controlador = null!;
    private DefaultHttpContext _http = null!;

    [SetUp]
    public void SetUp()
    {
        // Las mismas opciones que registra AddAppLocalization en la aplicación real.
        var culturas = new[] { new CultureInfo("es-ES"), new CultureInfo("en-US") };
        var opciones = new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture("es-ES"),
            SupportedCultures = culturas,
            SupportedUICultures = culturas
        };

        _http = new DefaultHttpContext();
        _controlador = new IdiomaController(Options.Create(opciones))
        {
            ControllerContext = new ControllerContext { HttpContext = _http }
        };
    }

    [TearDown]
    public void TearDown() => _controlador.Dispose();

    [Test]
    public void Index_LangSoportado_EscribeLaCookieYRedirigeALaRaiz()
    {
        // Act
        var resultado = _controlador.Index("en-US");

        // Assert: la redirección vuelve a la portada, que ya pintará en inglés.
        var redirect = resultado.Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be("/");

        var cookie = _http.Response.Headers.SetCookie.ToString();
        cookie.Should().Contain(CookieRequestCultureProvider.DefaultCookieName);
        cookie.Should().Contain("en-US");
    }

    [Test]
    public void Index_LangNoSoportado_CaeEnEspañol()
    {
        // Act: francés, que no está en la lista de la casa.
        var resultado = _controlador.Index("fr-FR");

        // Assert: se redirige igual, pero la cookie se queda en el valor por defecto.
        resultado.Should().BeOfType<RedirectResult>();
        _http.Response.Headers.SetCookie.ToString().Should().Contain("es-ES");
    }

    [Test]
    public void Index_SinLang_CaeEnEspañol()
    {
        // Act
        var resultado = _controlador.Index(null);

        // Assert
        resultado.Should().BeOfType<RedirectResult>();
        _http.Response.Headers.SetCookie.ToString().Should().Contain("es-ES");
    }

    [Test]
    public void Index_CadenaQueNoEsCultura_NoLanzaYCaenEspañol()
    {
        // Act: una cadena imposible puede lanzar CultureNotFoundException al construir
        // la cultura; el conmutador la tramita y no se le escapa ninguna excepción.
        var accion = () => _controlador.Index("esto no es una cultura");

        // Assert
        accion.Should().NotThrow();
        _http.Response.Headers.SetCookie.ToString().Should().Contain("es-ES");
    }
}
