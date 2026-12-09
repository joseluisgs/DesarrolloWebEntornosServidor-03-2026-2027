using Microsoft.AspNetCore.OutputCaching;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Registro de la caché de salida (output cache): guarda la respuesta entera y la
/// devuelve sin ejecutar la página ni la acción. Aquí viven las políticas con
/// etiqueta, que es como se declara qué se cachea y cómo se vacía después.
/// </summary>
public static class OutputCacheConfig
{
    /// <summary>
    /// Caducidad típica de la política de catálogo, en segundos.
    /// </summary>
    private const int SegundosCaducidad = 60;

    /// <summary>
    /// Etiqueta que lleva toda respuesta de catálogo: las escrituras la vacían
    /// con <c>IOutputCacheStore.EvictByTagAsync</c>.
    /// </summary>
    private const string Etiqueta = "productos";

    /// <summary>
    /// Registra la caché de salida con la política nombrada <c>productos</c>:
    /// sesenta segundos de caducidad, la etiqueta de invalidación y variación
    /// por las cabeceras Cookie y Accept-Language.
    /// </summary>
    /// <remarks>
    /// La variación por Cookie es lo que hace aceptable cachear el listado de este
    /// ejemplo: la página lleva el contador del carrito, los tokens anti-forgery de
    /// sus formularios y la preferencia de vista, todo dato por navegador. Sin esa
    /// variación, el segundo visitante se serviría la respuesta que era del primero.
    /// La variación por Accept-Language añade la segunda dimensión del ejemplo 10: la
    /// respuesta se pinta en el idioma de la petición, y ese idioma puede venir en la
    /// cabecera del navegador. La query ?lang no hace falta añadirla, porque la clave
    /// de la caché de salida ya incluye la URL entera, query incluida.
    /// El resto de la protección (solo GET, solo 200, sin usuarios identificados y
    /// sin guardar respuestas que fijen cookies) viene de la política por defecto,
    /// que esta política lleva dentro.
    /// </remarks>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddOutputCacheConfig(this IServiceCollection services)
    {
        services.AddOutputCache(options =>
        {
            options.AddPolicy(Etiqueta, politica => politica
                .Expire(TimeSpan.FromSeconds(SegundosCaducidad))
                .Tag(Etiqueta)
                .SetVaryByHeader(new[] { "Cookie", "Accept-Language" }));
        });

        return services;
    }

    /// <summary>
    /// Engancha el middleware de caché de salida en el conducto.
    /// Va después del enrutador y antes de los endpoints: solo así la caché sabe
    /// a qué endpoint apunta cada petición y puede servirla sin llegar hasta él.
    /// </summary>
    /// <param name="app">Aplicación en marcha.</param>
    /// <returns>IApplicationBuilder para encadenar.</returns>
    public static IApplicationBuilder UseOutputCacheConfig(this IApplicationBuilder app)
    {
        app.UseOutputCache();
        return app;
    }
}
