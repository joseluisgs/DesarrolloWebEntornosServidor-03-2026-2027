using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ProductosWeb.Shared.Dtos;

namespace ProductosWeb.Shared.Authorization;

/// <summary>
/// Manejador del requisito EsDueno: quien decide si el usuario de la petición es el
/// dueño del producto que quiere tocar. Se registra en AuthorizationConfig y la política
/// "EsDueno" lo invoca cuando el controlador o la página llaman a IAuthorizationService.
/// Si el recurso no es un ProductDto no se cumple nada: mejor negar que adivinar.
/// </summary>
public class EsDuenoHandler : AuthorizationHandler<EsDuenoRequirement, ProductDto>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        EsDuenoRequirement requirement,
        ProductDto producto)
    {
        if (producto is null)
        {
            return Task.CompletedTask;
        }

        // El dueño se identifica con la claim ClaimTypes.NameIdentifier, que Identity
        // monta al entrar con la cookie y que es el Id del usuario en AspNetUsers.
        var usuarioId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrEmpty(usuarioId)
            && string.Equals(usuarioId, producto.OwnerId, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
