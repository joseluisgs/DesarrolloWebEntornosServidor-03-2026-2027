using Microsoft.AspNetCore.Identity;
using ProductosWeb.Shared.Models;

namespace ProductosWeb.Shared.Data.Seed;

/// <summary>
/// Semilla de usuarios de Identity. Se ejecuta antes que ProductSeeder porque los
/// productos del catálogo necesitan un dueño y el dueño es un usuario real de
/// AspNetUsers. Es una clase inyectable como la del catálogo: resuelve UserManager
/// del mismo scope que usa la base de datos y se puede sustituir en los tests.
/// </summary>
/// <param name="manager">Gestor de usuarios de Identity.</param>
/// <param name="logger">Logger para dejar constancia de lo que se siembra.</param>
public class UserSeeder(UserManager<AppUser> manager, ILogger<UserSeeder> logger)
{
    /// <summary>Clave de los usuarios de ejemplo: cumple la política configurada en AuthenticationConfig.</summary>
    public const string Clave = "Clave1234!";

    /// <summary>Correos de los usuarios de ejemplo, en el orden en que se crean.</summary>
    public static readonly string[] Correos = ["ana@prueba.com", "luis@prueba.com"];

    /// <summary>
    /// Crea los usuarios que falten. Recargar la app no duplica nada: si el correo ya
    /// está en AspNetUsers, se salta ese usuario.
    /// </summary>
    /// <returns>Tarea asíncrona.</returns>
    public async Task SeedAsync()
    {
        logger.LogInformation("Sembrando los usuarios de ejemplo");

        foreach (var correo in Correos)
        {
            if (await manager.FindByEmailAsync(correo) is not null)
            {
                continue;
            }

            var usuario = new AppUser
            {
                UserName = correo,
                Email = correo,
                EmailConfirmed = true
            };

            var resultado = await manager.CreateAsync(usuario, Clave);

            if (resultado.Succeeded)
            {
                logger.LogInformation("Usuario de ejemplo creado: {Correo}", correo);
            }
            else
            {
                logger.LogWarning(
                    "No se pudo crear el usuario {Correo}: {Errores}",
                    correo,
                    string.Join(", ", resultado.Errors.Select(e => e.Description)));
            }
        }
    }
}
