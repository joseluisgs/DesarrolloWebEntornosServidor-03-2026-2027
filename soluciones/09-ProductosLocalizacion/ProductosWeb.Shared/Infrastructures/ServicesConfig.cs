using ProductosWeb.Shared.Services;
using ProductosWeb.Shared.Services.Cart;
using ProductosWeb.Shared.Services.Stats;
using ProductosWeb.Shared.Services.Storage;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de servicios de negocio.
/// </summary>
public static class ServicesConfig
{
    /// <summary>
    /// Registra los servicios del catálogo en el contenedor de dependencias.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IStorageService, StorageService>();
        services.AddScoped<ICartService, CartService>();

        // Singleton, no scoped: el contador de peticiones tiene que sobrevivir a la
        // petición que lo incrementa, o la línea siempre diría "peticion 1".
        services.AddSingleton<IStatsService, StatsService>();
        return services;
    }
}
