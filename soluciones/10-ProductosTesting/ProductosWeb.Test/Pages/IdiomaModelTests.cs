using System.Globalization;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ProductosWeb.RazorPages.Pages;

namespace ProductosWeb.Test.Pages;

/// <summary>
/// Tests del conmutador de idioma de la visión Razor Pages.
/// Hace lo mismo que su hermano MVC (validar, escribir la cookie, redirigir a la raíz),
/// pero la lógica vive en el handler OnGet de una página en lugar de en una acción.
/// </summary>
[TestFixture]
public class IdiomaModelTests
{
    private IdiomaModel _pagina = null!;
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
        _pagina = new IdiomaModel(Options.Create(opciones))
        {
            PageContext = new PageContext(new ActionContext(
                _http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary()))
        };
    }

    [Test]
    public void OnGet_LangSoportado_EscribeLaCookieYRedirigeALaRaiz()
    {
        // Act
        var resultado = _pagina.OnGet("en-US");

        // Assert
        var redirect = resultado.Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be("/");

        var cookie = _http.Response.Headers.SetCookie.ToString();
        cookie.Should().Contain(CookieRequestCultureProvider.DefaultCookieName);
        cookie.Should().Contain("en-US");
    }

    [Test]
    public void OnGet_LangNoSoportado_CaeEnEspañol()
    {
        // Act
        var resultado = _pagina.OnGet("fr-FR");

        // Assert
        resultado.Should().BeOfType<RedirectResult>();
        _http.Response.Headers.SetCookie.ToString().Should().Contain("es-ES");
    }

    [Test]
    public void OnGet_SinLang_CaeEnEspañol()
    {
        // Act
        var resultado = _pagina.OnGet(null);

        // Assert
        resultado.Should().BeOfType<RedirectResult>();
        _http.Response.Headers.SetCookie.ToString().Should().Contain("es-ES");
    }
}
