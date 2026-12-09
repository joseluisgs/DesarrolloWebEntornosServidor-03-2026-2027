using System.Globalization;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ProductosWeb.Shared.Infrastructures;

namespace ProductosWeb.Test.Config;

/// <summary>
/// Tests del concern de localización.
/// El comportamiento se comprueba montando el conducto real con UseAppLocalization y un
/// terminal que anota la cultura con la que llega la petición. El middleware decide la
/// cultura ANTES de pasar la petición y escribe Content-Language en la respuesta, así
/// que las dos cosas se leen desde el final del conducto.
/// </summary>
[TestFixture]
public class LocalizationConfigTests
{
    [SetUp]
    public void SetUp() => _culturaAnterior = CultureInfo.CurrentUICulture;

    [TearDown]
    public void TearDown()
    {
        // El middleware fija la cultura en el hilo de la prueba; se devuelve al salir
        // para que las demás pruebas empiecen con la suya.
        CultureInfo.CurrentUICulture = _culturaAnterior;
        CultureInfo.CurrentCulture = _culturaAnterior;
    }

    private CultureInfo _culturaAnterior = CultureInfo.InvariantCulture;

    [Test]
    public void AddAppLocalization_RegistraElLocalizadorYLasCulturasDeLaCasa()
    {
        // Arrange
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddAppLocalization();

        using var proveedor = servicios.BuildServiceProvider();

        // Assert: sin localizador no hay traducciones, y las opciones son las que el
        // middleware y el conmutador de idioma leen del contenedor.
        proveedor.GetService<IStringLocalizerFactory>().Should().NotBeNull();

        var opciones = proveedor.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;
        opciones.SupportedCultures!.Select(c => c.Name).Should().Equal("es-ES", "en-US");
        opciones.DefaultRequestCulture.Culture.Name.Should().Be("es-ES");
        opciones.ApplyCurrentCultureToResponseHeaders.Should().BeTrue();
        opciones.RequestCultureProviders![0].Should().BeOfType<QueryStringRequestCultureProvider>();
        opciones.RequestCultureProviders[1].Should().BeOfType<CookieRequestCultureProvider>();
        opciones.RequestCultureProviders[2].Should().BeOfType<AcceptLanguageHeaderRequestCultureProvider>();
    }

    [Test]
    public async Task PeticionSinNada_EspañolPorDefecto()
    {
        // Arrange
        using var conducto = new Conducto();

        // Act
        var resultado = await conducto.PeticionAsync();

        // Assert
        resultado.UICultura.Should().Be("es-ES");
        resultado.ContentLanguage.Should().Be("es-ES");
    }

    [Test]
    public async Task QueryLang_EseEsElIdioma()
    {
        // Arrange
        using var conducto = new Conducto();

        // Act
        var resultado = await conducto.PeticionAsync(query: "?lang=en-US");

        // Assert: la query es el primer proveedor y la marca llega también en la respuesta.
        resultado.UICultura.Should().Be("en-US");
        resultado.ContentLanguage.Should().Be("en-US");
    }

    [Test]
    public async Task CabeceraAcceptLanguage_SinQueryTambiénCuenta()
    {
        // Arrange
        using var conducto = new Conducto();

        // Act
        var resultado = await conducto.PeticionAsync(acceptLanguage: "en-US");

        // Assert
        resultado.UICultura.Should().Be("en-US");
        resultado.ContentLanguage.Should().Be("en-US");
    }

    [Test]
    public async Task CookieDeLaVisitaAnterior_MandaSobreLaCabecera()
    {
        // Arrange: el navegador vuelve con su cookie en español pero trae la cabecera
        // del sistema en inglés; la prioridad manda que gane la cookie. La cookie se
        // monta completa: nombre del proveedor + valor, que es como la envía el navegador.
        using var conducto = new Conducto();
        var cookie = CookieRequestCultureProvider.DefaultCookieName + "=" +
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("es-ES"));

        // Act
        var resultado = await conducto.PeticionAsync(cookie: cookie, acceptLanguage: "en-US");

        // Assert
        resultado.UICultura.Should().Be("es-ES");
    }

    [Test]
    public async Task QueryMandaSobreLaCookie()
    {
        // Arrange: alguien con la cookie en español pide ?lang=en-US a mano.
        using var conducto = new Conducto();
        var cookie = CookieRequestCultureProvider.DefaultCookieName + "=" +
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("es-ES"));

        // Act
        var resultado = await conducto.PeticionAsync(query: "?lang=en-US", cookie: cookie);

        // Assert: la query va la primera en la lista de proveedores.
        resultado.UICultura.Should().Be("en-US");
    }

    [Test]
    public async Task QueryDeUnIdiomaNoSoportado_CaeEnEspañol()
    {
        // Arrange
        using var conducto = new Conducto();

        // Act: francés, que la casa no lo lleva; no hay cabecera ni cookie que lo salve.
        var resultado = await conducto.PeticionAsync(query: "?lang=fr-FR");

        // Assert
        resultado.UICultura.Should().Be("es-ES");
        resultado.ContentLanguage.Should().Be("es-ES");
    }

    /// <summary>
    /// Conducto de prueba: el middleware de localización real y un terminal que anota
    /// la cultura con la que llega la petición, que es lo que la vista vería después.
    /// </summary>
    private sealed class Conducto : IDisposable
    {
        private readonly ServiceProvider _proveedor;
        private readonly RequestDelegate _conducto;
        private string _uiCultura = string.Empty;
        private string _contentLanguage = string.Empty;

        public Conducto()
        {
            var servicios = new ServiceCollection();
            servicios.AddLogging();
            servicios.AddAppLocalization();
            _proveedor = servicios.BuildServiceProvider();

            var aplicacion = new ApplicationBuilder(_proveedor);

            // Igual que en Program.cs: el conducto localizador va antes que todo lo demás.
            aplicacion.UseAppLocalization();

            aplicacion.Run(contexto =>
            {
                _uiCultura = CultureInfo.CurrentUICulture.Name;
                _contentLanguage = contexto.Response.Headers.ContentLanguage.ToString();
                return Task.CompletedTask;
            });

            _conducto = aplicacion.Build();
        }

        /// <summary>
        /// Ejecuta una petición con los tres ingredientes que puede traer un idioma.
        /// </summary>
        /// <param name="query">Query de la petición, por ejemplo ?lang=en-US.</param>
        /// <param name="cookie">Cookie de cultura del navegador.</param>
        /// <param name="acceptLanguage">Cabecera Accept-Language del navegador.</param>
        /// <returns>Cultura vista por el terminal y cabecera Content-Language.</returns>
        public async Task<Resultado> PeticionAsync(
            string query = "", string? cookie = null, string? acceptLanguage = null)
        {
            var contexto = new DefaultHttpContext { RequestServices = _proveedor };
            contexto.Request.Path = "/";
            contexto.Request.QueryString = new QueryString(query);

            if (cookie is not null)
            {
                contexto.Request.Headers.Cookie = cookie;
            }

            if (acceptLanguage is not null)
            {
                contexto.Request.Headers.AcceptLanguage = acceptLanguage;
            }

            await _conducto(contexto);

            return new Resultado(_uiCultura, _contentLanguage);
        }

        public void Dispose() => _proveedor.Dispose();
    }

    /// <summary>Lo que se observa de cada petición.</summary>
    /// <param name="UICultura">Cultura de interfaz con la que llegó al final del conducto.</param>
    /// <param name="ContentLanguage">Cabecera Content-Language de la respuesta.</param>
    private sealed record Resultado(string UICultura, string ContentLanguage);
}
