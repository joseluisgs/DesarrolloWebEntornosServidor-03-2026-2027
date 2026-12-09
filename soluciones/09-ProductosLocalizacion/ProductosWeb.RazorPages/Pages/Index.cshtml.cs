using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace ProductosWeb.RazorPages.Pages;

/// <summary>
/// Portada localizada de la visión Razor Pages.
/// Es la página que enseña el tema 22 entero: el mismo texto llega por los dos
/// caminos (el localizador de la vista y el de la lógica), y los formatos de precio,
/// IVA y fecha se piden a la cultura de la petición, nunca a secas.
/// Sin la línea @model de la vista, esta página se pintaría pero OnGet no se ejecutaría.
/// </summary>
/// <param name="localizador">Localizador de cadena del recurso compartido.</param>
public class IndexModel(IStringLocalizer<SharedResource> localizador) : PageModel
{
    /// <summary>Saludo que pinta la lógica, con el localizador de cadena.</summary>
    public string SaludoLogica { get; private set; } = string.Empty;

    /// <summary>Cultura activa de la petición, por ejemplo es-ES o en-US.</summary>
    public string Cultura { get; private set; } = string.Empty;

    /// <summary>Valor de muestra que la vista formatea como moneda y como porcentaje.</summary>
    public decimal Precio { get; private set; } = 0.21m;

    /// <summary>
    /// Prepara los datos de la portada con la cultura que el middleware ya fijó.
    /// </summary>
    public void OnGet()
    {
        SaludoLogica = localizador["Saludo"];
        Cultura = CultureInfo.CurrentUICulture.Name;
    }
}
