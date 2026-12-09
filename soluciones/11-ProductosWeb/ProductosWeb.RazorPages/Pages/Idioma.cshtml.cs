using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace ProductosWeb.RazorPages.Pages;

/// <summary>
/// Conmutador de idioma de la visión Razor Pages.
/// Escribe la cookie de cultura y redirige a la portada: la elección sobrevive a la
/// siguiente petición, que ya no trae ni query ni cabecera ninguna.
/// La cultura se acota a la lista soportada ANTES de escribir la cookie: la cookie de
/// idioma cambia el texto de la interfaz, pero no es de identidad y no debe llevar
/// valores que la aplicación no vaya a aceptar.
/// </summary>
/// <param name="opciones">Opciones de localización con las culturas soportadas.</param>
public class IdiomaModel(IOptions<RequestLocalizationOptions> opciones) : PageModel
{
    /// <summary>
    /// Recibe el idioma pedido (?lang=en-US), lo valida y lo guarda en la cookie
    /// .AspNetCore.Culture. Un idioma no soportado o una cadena imposible cae en
    /// español, que es el valor por defecto de la casa.
    /// </summary>
    /// <param name="lang">Cultura pedida, por ejemplo en-US o es-ES.</param>
    /// <returns>Redirección a la portada, que ya pintará con la cultura nueva.</returns>
    public IActionResult OnGet(string? lang)
    {
        var culturas = opciones.Value.SupportedCultures ?? [];
        CultureInfo? cultura = null;

        if (!string.IsNullOrWhiteSpace(lang))
        {
            // new CultureInfo(...) puede lanzar CultureNotFoundException con cadenas
            // que no son cultura ninguna; se acota a la lista soportada en cuanto
            // existe, antes de que la cookie llegue a escribirse.
            try
            {
                cultura = new CultureInfo(lang);
            }
            catch (CultureNotFoundException)
            {
                cultura = null;
            }
        }

        if (cultura is null || !culturas.Any(c => c.Name == cultura.Name))
        {
            cultura = new CultureInfo("es-ES");
        }

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(cultura)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });

        return Redirect("/");
    }
}
