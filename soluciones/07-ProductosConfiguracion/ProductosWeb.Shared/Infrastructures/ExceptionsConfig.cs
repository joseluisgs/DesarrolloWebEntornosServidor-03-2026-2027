using ProductosWeb.Shared.Middleware;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Registro del conducto de errores compartido por las dos visiones.
/// </summary>
public static class ExceptionsConfig
{
    /// <summary>
    /// Registra el manejador global de excepciones. Como implementa <c>IMiddleware</c>,
    /// se crea por petición a partir del contenedor: por eso va en servicios y no en el
    /// <c>Program.cs</c>, que solo lo engancha con <c>UseMiddleware</c>.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddGlobalExceptionHandler(this IServiceCollection services)
    {
        services.AddTransient<GlobalExceptionHandler>();
        return services;
    }
}
