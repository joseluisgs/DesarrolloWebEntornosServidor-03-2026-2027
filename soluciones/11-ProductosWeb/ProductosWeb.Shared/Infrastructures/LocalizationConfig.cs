using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de localización del tema 22.
/// Igual que los demás concerns: un método para los servicios y otro para el conducto.
/// Las opciones se registran en el contenedor, no se crean sueltas en el conducto, porque
/// las lee más de uno: el middleware de la petición decide la cultura con ellas y el
/// conmutador de idioma comprueba contra las mismas cuáles son las culturas soportadas.
/// Las dos visiones del ejemplo comparten este fichero; lo que no pueden compartir es el
/// recurso SharedResource, porque cada visión tiene el suyo en su propio ensamblado.
/// </summary>
public static class LocalizationConfig
{
    /// <summary>
    /// Registra los servicios de localización (IStringLocalizer, IHtmlLocalizer...) y
    /// las opciones con las dos culturas de la casa. Sin ResourcesPath: el recurso
    /// emparejado con la clase marcadora toma el nombre de la clase, así que los .resx
    /// viven en la raíz del proyecto, junto al marcador.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddAppLocalization(this IServiceCollection services)
    {
        services.AddLocalization();

        services.Configure<RequestLocalizationOptions>(opciones =>
        {
            var culturas = new[]
            {
                new CultureInfo("es-ES"),
                new CultureInfo("en-US")
            };

            opciones.DefaultRequestCulture = new RequestCulture("es-ES");
            opciones.SupportedCultures = culturas;
            opciones.SupportedUICultures = culturas;

            // La respuesta publica la cultura con la que se ha atendido en Content-Language:
            // es la marca con la que se comprueba, en las herramientas, que la petición
            // salió realmente en el idioma pedido.
            opciones.ApplyCurrentCultureToResponseHeaders = true;

            // La query viaja como ?lang=en-US: la clave lang es decisión de casa,
            // porque la que trae el framework es culture.
            var proveedorQuery = new QueryStringRequestCultureProvider
            {
                QueryStringKey = "lang",
                UIQueryStringKey = "lang"
            };

            // El orden es el de prioridad: manda la query, después la cookie de la
            // sesión anterior y por último la cabecera Accept-Language del navegador.
            opciones.RequestCultureProviders = new List<IRequestCultureProvider>
            {
                proveedorQuery,
                new CookieRequestCultureProvider(),
                new AcceptLanguageHeaderRequestCultureProvider()
            };
        });

        return services;
    }

    /// <summary>
    /// Engancha el middleware que fija la cultura de cada petición. Sin argumentos:
    /// las opciones ya están en el contenedor, registradas por AddAppLocalization, y
    /// el middleware las lee de ahí con IOptions.
    /// </summary>
    /// <param name="app">Constructor de la aplicación.</param>
    /// <returns>IApplicationBuilder para encadenar.</returns>
    public static IApplicationBuilder UseAppLocalization(this IApplicationBuilder app)
    {
        app.UseRequestLocalization();
        return app;
    }
}
