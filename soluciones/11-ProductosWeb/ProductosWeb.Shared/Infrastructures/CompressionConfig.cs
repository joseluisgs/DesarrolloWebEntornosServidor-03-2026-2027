using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Registro de la compresión de respuestas (Brotli y gzip).
/// El texto viaja más pequeño sin perder una sola letra y el navegador lo deshace
/// en su sitio: es la técnica que más bytes ahorra con menos código.
/// </summary>
public static class CompressionConfig
{
    /// <summary>
    /// Declara los dos proveedores de compresión, con nivel <c>Fastest</c> para que
    /// el servidor no se quede cosiendo mientras la red espera, y habilita la
    /// compresión en HTTPS, que el framework deja apagada por defecto.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddResponseCompressionConfig(this IServiceCollection services)
    {
        services.AddResponseCompression(options =>
        {
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
            options.EnableForHttps = true;
        });

        // El nivel por defecto es Fastest en los dos proveedores; se fija en explícito
        // para que la intención se vea en el código: en una web viva se prefiere
        // rapidez, con casi el mismo ahorro y mucha menos CPU.
        services.Configure<BrotliCompressionProviderOptions>(opciones =>
            opciones.Level = CompressionLevel.Fastest);
        services.Configure<GzipCompressionProviderOptions>(opciones =>
            opciones.Level = CompressionLevel.Fastest);

        return services;
    }

    /// <summary>
    /// Engancha el middleware de compresión en el conducto.
    /// Va lo más arriba posible: todo lo que venga detrás (estáticos, vistas,
    /// páginas e incluso las respuestas servidas desde la caché de salida)
    /// sale comprimido.
    /// </summary>
    /// <param name="app">Aplicación en marcha.</param>
    /// <returns>IApplicationBuilder para encadenar.</returns>
    public static IApplicationBuilder UseResponseCompressionConfig(this IApplicationBuilder app)
    {
        app.UseResponseCompression();
        return app;
    }
}
