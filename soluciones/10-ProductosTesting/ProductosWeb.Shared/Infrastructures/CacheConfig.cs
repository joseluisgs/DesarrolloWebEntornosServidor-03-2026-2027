namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Registro de la caché en memoria del servidor (<c>IMemoryCache</c>).
/// Es la primera técnica del punto 21: un almacén clave-valor dentro del proceso,
/// consultado en nanosegundos, para no repetir entre peticiones un cálculo que
/// no cambia a cada momento.
/// </summary>
public static class CacheConfig
{
    /// <summary>
    /// Registra <c>IMemoryCache</c> en el contenedor.
    /// El valor se consulta con <c>GetOrCreateAsync</c> y SIEMPRE con caducidad:
    /// un valor sin fecha de consumo preferente se queda para una vez que el mundo
    /// ha cambiado y la caché empieza a enseñar mentiras.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddCaching(this IServiceCollection services)
    {
        services.AddMemoryCache();
        return services;
    }
}
