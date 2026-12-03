using Microsoft.AspNetCore.Authorization;
using ProductosWeb.Shared.Authorization;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de la autorización sobre recursos.
/// Aquí solo se engancha lo que el atributo [Authorize] no puede decir: que el
/// producto que se quiere editar pertenece al usuario de la petición.
/// </summary>
public static class AuthorizationConfig
{
    /// <summary>Nombre de la política de dueño: el que piden Editar y Eliminar.</summary>
    public const string PoliticaEsDueno = "EsDueno";

    /// <summary>
    /// Registra el manejador de EsDueno y la política que lo usa.
    /// El manejador es singleton porque no guarda estado: recibe el recurso y los claims
    /// y devuelve una decisión. La política "EsDueno" es la que se pide con
    /// IAuthorizationService.AuthorizeAsync(usuario, producto, "EsDueno").
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddResourcePolicies(this IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationHandler, EsDuenoHandler>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(PoliticaEsDueno, policy =>
                policy.Requirements.Add(EsDuenoRequirement.Instancia));
        });

        return services;
    }
}
