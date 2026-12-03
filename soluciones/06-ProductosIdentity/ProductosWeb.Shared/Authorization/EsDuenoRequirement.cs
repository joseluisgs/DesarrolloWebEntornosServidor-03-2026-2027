using Microsoft.AspNetCore.Authorization;

namespace ProductosWeb.Shared.Authorization;

/// <summary>
/// Requisito de autorización sobre recursos: "solo quien creó el producto puede editarlo".
/// Es un marcador sin datos: toda la información vive en el recurso (el ProductDto) y en
/// los claims del usuario, así que basta una instancia única para toda la app.
/// El tema 19.3.5 lo llama requisito de recurso y se empareja con EsDuenoHandler.
/// </summary>
public sealed class EsDuenoRequirement : IAuthorizationRequirement
{
    /// <summary>Instancia única: los requisitos sin estado se pueden compartir.</summary>
    public static EsDuenoRequirement Instancia { get; } = new();
}
