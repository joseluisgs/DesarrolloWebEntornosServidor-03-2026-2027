using Microsoft.AspNetCore.Authentication;
using ProductosWeb.Shared.Enums;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Puertas de login externo (OAuth 2.0), activables por configuración.
///
/// La aplicación conoce cuatro puertas: Google, Microsoft, GitHub y Twitter.
/// Cada una solo se registra si Auth:{Proveedor}:Enabled está en true y hay credenciales:
/// con la puerta cerrada, el esquema ni siquiera existe y el intento de entrar por ahí
/// responde 404 en lugar de lanzar una excepción. Los ClientId y ClientSecret van en
/// user-secrets o variables de entorno, nunca en appsettings.json:
///   dotnet user-secrets set "Google:ClientId" "xxxx.apps.googleusercontent.com"
///
/// La puerta principal (Identity con cookies) ya la registró AuthenticationConfig en
/// AddIdentityCookies: aquí solo se añaden esquemas de proveedores encima y el esquema
/// por defecto sigue siendo la cookie de identidad.
/// </summary>
public static class OAuthConfig
{
    /// <summary>Los cuatro nombres de puerta que se ofrecen en la vista de acceso.</summary>
    public static readonly string[] Proveedores = ["Google", "Microsoft", "GitHub", "Twitter"];

    /// <summary>
    /// Las cuatro puertas que conoce la aplicación: el nombre que se usa en la URL a la
    /// izquierda y, a la derecha, el esquema que se registra y la clave de configuración
    /// donde mira si está abierta. "MicrosoftAccount" entra como alias de "Microsoft"
    /// porque es como se escribe el esquema de Microsoft.
    /// </summary>
    private static readonly Dictionary<string, (string Esquema, string Clave)> Puertas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Google"] = ("Google", "Google"),
            ["Microsoft"] = ("MicrosoftAccount", "Microsoft"),
            ["MicrosoftAccount"] = ("MicrosoftAccount", "Microsoft"),
            ["GitHub"] = ("GitHub", "GitHub"),
            ["Twitter"] = ("Twitter", "Twitter")
        };

    /// <summary>
    /// Devuelve el esquema de un proveedor o null si la aplicación no lo conoce.
    /// </summary>
    /// <param name="proveedor">Nombre del proveedor (sin distinguir mayúsculas).</param>
    /// <returns>El esquema OAuth, o null si el proveedor no existe.</returns>
    public static string? Esquema(string? proveedor) =>
        proveedor is not null && Puertas.TryGetValue(proveedor, out var puerta) ? puerta.Esquema : null;

    /// <summary>
    /// Dice en qué estado está una puerta según la configuración actual.
    /// </summary>
    /// <param name="configuration">Configuración de la app (appsettings + user-secrets + variables de entorno).</param>
    /// <param name="proveedor">Nombre del proveedor (sin distinguir mayúsculas).</param>
    /// <returns>El estado de la puerta; NoExiste si el proveedor no es de los conocidos.</returns>
    public static PuertaEstado Estado(IConfiguration configuration, string? proveedor)
    {
        if (proveedor is null || !Puertas.TryGetValue(proveedor, out var puerta))
        {
            return PuertaEstado.NoExiste;
        }

        if (!configuration.GetValue<bool>($"Auth:{puerta.Clave}:Enabled"))
        {
            return PuertaEstado.Cerrada;
        }

        var clientId = configuration[$"{puerta.Clave}:ClientId"];
        var clientSecret = configuration[$"{puerta.Clave}:ClientSecret"];

        return string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret)
            ? PuertaEstado.SinCredenciales
            : PuertaEstado.Abierta;
    }

    /// <summary>
    /// Motivo legible por el que una puerta no está abierta, para poder explicarlo
    /// en la vista que responde el 404. Devuelve null si la puerta está abierta.
    /// </summary>
    /// <param name="configuration">Configuración de la app.</param>
    /// <param name="proveedor">Nombre del proveedor (sin distinguir mayúsculas).</param>
    /// <returns>El motivo en español, o null si la puerta se puede usar.</returns>
    public static string? MotivoPuerta(IConfiguration configuration, string proveedor) =>
        Estado(configuration, proveedor) switch
        {
            PuertaEstado.NoExiste =>
                $"No existe la puerta \"{proveedor}\". Las que conoce esta aplicación son Google, Microsoft, GitHub y Twitter.",
            PuertaEstado.Cerrada =>
                $"La puerta de {proveedor} está cerrada: su Enabled sigue a false en la sección Auth de appsettings.json.",
            PuertaEstado.SinCredenciales =>
                $"La puerta de {proveedor} está activada, pero le faltan el ClientId y el ClientSecret en user-secrets.",
            _ => null
        };

    /// <summary>
    /// Registra solo las puertas abiertas y con credenciales.
    /// Un único AddAuthentication() como menú: los esquemas por defecto (la cookie de
    /// Identity) ya los puso AddIdentityCookies, aquí solo se añaden proveedores encima.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="configuration">Configuración de la app (sección Auth más las credenciales).</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddExternalGates(this IServiceCollection services, IConfiguration configuration)
    {
        var auth = services.AddAuthentication();

        // Cada puerta sigue el mismo patrón: solo se registra si está abierta y con
        // credenciales completas. Si no, la app no conoce el esquema y el 404 lo
        // resuelve la vista de cuenta al recibir la petición.
        if (configuration.GetValue<bool>("Auth:Google:Enabled"))
        {
            var clientId = configuration["Google:ClientId"];
            var clientSecret = configuration["Google:ClientSecret"];

            if (!string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret))
            {
                auth.AddGoogle(options =>
                {
                    options.ClientId = clientId;
                    options.ClientSecret = clientSecret;
                    options.UsePkce = true;
                });
            }
        }

        if (configuration.GetValue<bool>("Auth:Microsoft:Enabled"))
        {
            var clientId = configuration["Microsoft:ClientId"];
            var clientSecret = configuration["Microsoft:ClientSecret"];

            if (!string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret))
            {
                auth.AddMicrosoftAccount(options =>
                {
                    options.ClientId = clientId;
                    options.ClientSecret = clientSecret;
                });
            }
        }

        if (configuration.GetValue<bool>("Auth:GitHub:Enabled"))
        {
            var clientId = configuration["GitHub:ClientId"];
            var clientSecret = configuration["GitHub:ClientSecret"];

            if (!string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret))
            {
                auth.AddGitHub(options =>
                {
                    options.ClientId = clientId;
                    options.ClientSecret = clientSecret;
                });
            }
        }

        if (configuration.GetValue<bool>("Auth:Twitter:Enabled"))
        {
            var clientId = configuration["Twitter:ClientId"];
            var clientSecret = configuration["Twitter:ClientSecret"];

            if (!string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret))
            {
                auth.AddTwitter(options =>
                {
                    options.ConsumerKey = clientId;
                    options.ConsumerSecret = clientSecret;
                });
            }
        }

        return services;
    }
}
