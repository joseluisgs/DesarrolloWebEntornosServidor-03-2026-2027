namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de la sesión: el almacén donde viven los datos de cada visitante
/// y el accessor que da acceso al contexto HTTP desde los servicios compartidos.
/// </summary>
public static class SessionConfig
{
    /// <summary>
    /// Registra la sesión en memoria y el acceso al contexto HTTP.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="nombreCookie">
    /// Nombre de la cookie de sesión. Las cookies ignoran el puerto, así que en el mismo
    /// navegador localhost:5089 y localhost:5090 comparten cookies: cada visión nombra la
    /// suya para que al alternar entre las dos no se pisoten las sesiones.
    /// </param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddSessionState(this IServiceCollection services, string nombreCookie)
    {
        // El almacén donde viven las sesiones: la cookie solo lleva el identificador,
        // así que hace falta un sitio donde poner los datos. Este es uno en memoria,
        // de un solo servidor; en el ejemplo de despliegue lo sustituye Redis.
        services.AddDistributedMemoryCache();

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
