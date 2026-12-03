using Microsoft.Extensions.Options;
using ProductosWeb.Shared.Config;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de las opciones tipadas: liga cada sección del JSON a su clase y
/// declara la validación que se ejecuta al arrancar. Si la sección obligatoria viene
/// vacía, la aplicación no llega a escuchar peticiones: falla en el arranque, no a mitad
/// de una petición.
/// </summary>
public static class OptionsConfig
{
    /// <summary>
    /// Liga las secciones <c>App</c> y <c>Storage</c> a sus clases tipadas y añade la
    /// validación de <see cref="AppConfig" /> con <c>ValidateOnStart</c>.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="configuration">Configuración de la aplicación (appsettings + secretos + variables de entorno).</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddAppOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1) Las secciones se convierten en objetos que viajan por inyección.
        services.Configure<AppConfig>(configuration.GetSection("App"));
        services.Configure<StorageConfig>(configuration.GetSection("Storage"));

        // 2) Validación al arrancar: el mensaje es obligatorio y la lista blanca,
        //    no vacía. ValidateOnStart ejecuta la validación al crear el primer
        //    resolver de opciones, es decir, en el arranque.
        services.AddOptions<AppConfig>()
            .Validate(
                config => !string.IsNullOrWhiteSpace(config.Mensaje),
                "App:Mensaje no puede estar vacío: revisa appsettings.json y la variante del entorno.")
            .ValidateOnStart();

        services.AddOptions<StorageConfig>()
            .Validate(
                config => config.MaxFileSize > 0,
                "Storage:MaxFileSize tiene que ser mayor que cero.")
            .Validate(
                config => config.AllowedExtensions is { Length: > 0 },
                "Storage:AllowedExtensions no puede estar vacía.")
            .ValidateOnStart();

        return services;
    }
}
