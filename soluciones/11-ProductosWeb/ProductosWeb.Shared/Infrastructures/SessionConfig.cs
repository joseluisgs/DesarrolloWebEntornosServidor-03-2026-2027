namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de la sesión: el almacén donde viven los datos de cada visitante
/// y el accessor que da acceso al contexto HTTP desde los servicios compartidos.
/// </summary>
public static class SessionConfig
{
    /// <summary>
    /// Registra la sesión y el acceso al contexto HTTP.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="nombreCookie">
    /// Nombre de la cookie de sesión. Las cookies ignoran el puerto, así que en el mismo
    /// navegador localhost:5099 y localhost:5104 comparten cookies: cada visión nombra la
    /// suya para que al alternar entre las dos no se pisoten las sesiones.
    /// </param>
    /// <param name="redis">
    /// Dirección de Redis (por ejemplo <c>redis:6379</c>). Vacío: la sesión se guarda en
    /// memoria del proceso, que es lo que vale en local; con valor, la sesión vive en
    /// Redis y sobrevive a reinicios y a varias copias del contenedor.
    /// </param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddSessionState(
        this IServiceCollection services,
        string nombreCookie,
        string? redis = null)
    {
        // El almacén donde viven las sesiones: la cookie solo lleva el identificador,
        // así que hace falta un sitio donde poner los datos. En local es memoria del
        // proceso; en el compose del ejemplo 11 lo sustituye Redis, que es compartido
        // por las dos visiones y no muere con el contenedor.
        if (string.IsNullOrWhiteSpace(redis))
        {
            services.AddDistributedMemoryCache();
        }
        else
        {
            services.AddStackExchangeRedisCache(opciones =>
            {
                opciones.Configuration = redis;
                opciones.InstanceName = "productos:";
            });
        }

        services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(20);
            options.Cookie.Name = nombreCookie;
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });

        // Da la sesión a los servicios del proyecto compartido (el carrito).
        services.AddHttpContextAccessor();

        return services;
    }
}
