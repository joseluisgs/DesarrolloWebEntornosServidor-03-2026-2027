using Microsoft.AspNetCore.Identity;

namespace ProductosWeb.Shared.Models;

/// <summary>
/// Usuario de la aplicación, con lo que ya trae Identity.
/// Hereda de IdentityUser, que aporta Id, UserName, Email, PasswordHash,
/// los campos de seguridad (fallidos, bloqueo) y el lockout; no hace falta
/// añadir nada más para el catálogo: el dueño de un producto se identifica
/// con su Id, que es el valor de la claim ClaimTypes.NameIdentifier.
/// </summary>
public class AppUser : IdentityUser
{
}
