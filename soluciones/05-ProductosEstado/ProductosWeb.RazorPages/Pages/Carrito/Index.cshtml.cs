using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Models.Cart;
using ProductosWeb.Shared.Services;
using ProductosWeb.Shared.Services.Cart;

namespace ProductosWeb.RazorPages.Pages.Carrito;

/// <summary>
/// Página del carrito guardado en la sesión del navegador.
/// No hay base de datos detrás: el servicio escribe en la sesión de la petición y lo
/// que se escriba ahí muere cuando muere esa sesión. Los handlers de POST cierran con
/// el patrón Post-Redirect-Get y el mensaje viaja en TempData.
/// </summary>
/// <param name="carrito">Carrito en sesión.</param>
/// <param name="servicio">Catálogo: sirve para mirar si el producto existe antes de añadirlo.</param>
public class IndexModel(ICartService carrito, IProductService servicio) : PageModel
{
    /// <summary>Líneas que hay ahora en la sesión.</summary>
    public IReadOnlyList<CartLine> Lineas { get; private set; } = [];

    /// <summary>
    /// Pinta el carrito con las líneas de la sesión.
    /// </summary>
    public void OnGet() => Lineas = carrito.GetLines();

    /// <summary>
    /// Añade una unidad del producto. En el formulario solo viaja el identificador:
    /// el precio lo manda el servidor, que es quien lo lee del catálogo.
    /// El nombre del handler es el valor de asp-page-handler en la vista.
    /// </summary>
    /// <param name="id">Identificador del producto que se añade.</param>
    /// <returns>Redirect al carrito con el aviso en TempData.</returns>
    public async Task<IActionResult> OnPostAnadirAsync(long id)
    {
        var producto = await servicio.GetByIdAsync(id);
        if (producto is null)
        {
            TempData["Error"] = "El producto que intentabas añadir ya no existe";
            return RedirectToPage("/Productos/Index");
        }

        var linea = carrito.Add(producto);
        TempData["Exito"] = $"\"{linea.Nombre}\" se ha añadido al carrito";
        return RedirectToPage();
    }

    /// <summary>
    /// Quita la línea entera del producto indicado.
    /// </summary>
    /// <param name="id">Identificador del producto que se quita.</param>
    /// <returns>Redirect al carrito con el aviso en TempData.</returns>
    public IActionResult OnPostQuitarAsync(long id)
    {
        var quitada = carrito.Remove(id);

        TempData[quitada ? "Exito" : "Error"] = quitada
            ? "Producto retirado del carrito"
            : "Ese producto ya no estaba en el carrito";

        return RedirectToPage();
    }

    /// <summary>
    /// Vacía el carrito entero: borra la clave de la sesión.
    /// </summary>
    /// <returns>Redirect al carrito con el aviso en TempData.</returns>
    public IActionResult OnPostVaciarAsync()
    {
        carrito.Clear();
        TempData["Exito"] = "Carrito vaciado";
        return RedirectToPage();
    }
}
