using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using ProductosWeb.Shared.Data;
using ProductosWeb.Shared.Models;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de ASP.NET Core Identity con cookie de acceso.
/// La colección de servicios es la misma para las dos visiones: solo cambia el nombre
/// de la cookie, que se recibe como parámetro. Las cookies ignoran el puerto, así que
/// con la misma cookie localhost:5089 y localhost:5090 se pisarían la identidad al
/// alternar entre la visión MVC y la visión Razor Pages.
/// </summary>
public static class AuthenticationConfig
{
    /// <summary>
    /// Registra Identity sobre el contexto del catálogo y configura su cookie.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="vista">Nombre de la visión: "MVC" o "RazorPages"; va al final de la cookie.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddIdentityCookies(this IServiceCollection services, string vista)
    {
        services.AddIdentity<AppUser, IdentityRole>(options =>
        {
            // Esquema 3: añade la tabla AspNetUserPasskeys. Sin esta línea Identity
            // crea el esquema antiguo y guardar una passkey falla en el arranque del guardado.
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;

            // Política de contraseña del ejemplo: 8 caracteres como mínimo, con
            // mayúscula, dígito y símbolo. "Clave1234!" de la semilla la cumple.
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;

            // Dos usuarios no pueden compartir correo.
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<ProductsDbContext>()
        .AddDefaultTokenProviders();

        // La cookie de identidad de la aplicación, con nombre propio de cada visión.
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = $".AspNetCore.Identity.Application.{vista}";
            options.Cookie.HttpOnly = true;
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
            options.SlidingExpiration = true;
        });

        // La cookie temporal del login externo también se nombra por visión: es la que
        // guarda los claims del proveedor entre la ida y la vuelta de OAuth 2.0.
        services.Configure<CookieAuthenticationOptions>(IdentityConstants.ExternalScheme, options =>
        {
            options.Cookie.Name = $".AspNetCore.Identity.External.{vista}";
        });

        return services;
    }
}
