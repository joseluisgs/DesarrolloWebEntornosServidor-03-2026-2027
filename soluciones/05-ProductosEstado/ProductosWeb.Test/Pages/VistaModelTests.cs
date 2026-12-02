using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using NUnit.Framework;
using ProductosWeb.RazorPages.Pages.Productos;
using ProductosWeb.Shared.Extensions;

namespace ProductosWeb.Test.Pages;

/// <summary>
/// Tests de la página que escribe la cookie de preferencia.
/// Lo que se comprueba es la cabecera Set-Cookie que sale del servidor: valor y
/// marcas (HttpOnly, SameSite, Expires) tal y como las verá F12.
/// </summary>
[TestFixture]
public class VistaModelTests
{
    private VistaModel _pagina = null!;
    private DefaultHttpContext _http = null!;

    [SetUp]
    public void SetUp()
    {
        _http = new DefaultHttpContext();

        var contexto = new PageContext(new ActionContext(
            _http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary()));

        contexto.ViewData = new ViewDataDictionary(
            new EmptyModelMetadataProvider(), new ModelStateDictionary());

        _pagina = new VistaModel { PageContext = contexto };
    }

    /// <summary>
    /// Devuelve la cabecera Set-Cookie que escribió la página en esta petición.
    /// </summary>
    /// <returns>Texto de la cabecera.</returns>
    private string CookieEscrita() => _http.Response.Headers.SetCookie.ToString();

    [Test]
    public void OnGet_ModoFichas_EscribeLaCookieConSusMarcas()
    {
        // Act
        var resultado = _pagina.OnGet("fichas");

        // Assert: valor y atributos, igual que los leerá F12.
        var cookie = CookieEscrita();
        cookie.Should().Contain($"{ViewPreference.CookieName}=fichas");
        cookie.Should().Contain("httponly");
        cookie.Should().Contain("samesite=lax");
        cookie.Should().Contain("expires=");

        var redirect = resultado.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.PageName.Should().Be("/Productos/Index");
    }

    [Test]
    public void OnGet_ModoQueNoEscribioElServidor_EscribeElPorDefecto()
    {
        // Act: un valor manipulado en la query no llega a la vista.
        _pagina.OnGet("hexagonos");

        // Assert
        CookieEscrita().Should().Contain($"{ViewPreference.CookieName}={ViewPreference.Default}");
    }
}
