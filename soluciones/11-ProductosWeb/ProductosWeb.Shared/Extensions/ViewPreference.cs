using Microsoft.AspNetCore.Http;

namespace ProductosWeb.Shared.Extensions;

/// <summary>
/// Preferencia de vista del catálogo: tabla o fichas.
/// Vive en una cookie que escribe el servidor; aquí quedan el nombre y los valores
/// válidos para que las dos visiones lean y escriban exactamente lo mismo.
/// </summary>
public static class ViewPreference
{
    /// <summary>Nombre de la cookie (se ve en F12, Application &gt; Cookies).</summary>
    public const string CookieName = "preferencia_vista";

    /// <summary>Valor para la vista de tabla.</summary>
    public const string Table = "tabla";

    /// <summary>Valor para la vista de fichas.</summary>
    public const string Cards = "fichas";

    /// <summary>Lo que se pinta si todavía no hay cookie.</summary>
    public const string Default = Table;

    /// <summary>
    /// Lee la cookie y devuelve el modo pedido, o el de por defecto si la cookie no
    /// existe o trae un valor que el servidor no escribió: leer una cookie que nadie
    /// escribió no da error, solo null, y aquí ese null cae en el modo de por defecto.
    /// </summary>
    /// <param name="request">Petición de la que se lee la cookie.</param>
    /// <returns>Modo de vista válido: tabla o fichas.</returns>
    public static string Read(HttpRequest request) =>
        request.Cookies[CookieName] is { } modo && IsValid(modo) ? modo : Default;

    /// <summary>
    /// Comprueba que el modo sea uno de los dos que sabe pintar la vista.
    /// </summary>
    /// <param name="modo">Valor recibido, que puede venir de la query o de una cookie ajena.</param>
    /// <returns>true si es tabla o fichas.</returns>
    public static bool IsValid(string? modo) => modo is Table or Cards;
}
