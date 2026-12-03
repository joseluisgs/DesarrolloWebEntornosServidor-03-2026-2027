using Microsoft.AspNetCore.Mvc;
using ProductosWeb.Shared.Services;
using ProductosWeb.Shared.Services.Cart;

namespace ProductosWeb.Mvc.Controllers;

/// <summary>
/// Carrito de la compra guardado en la sesión del navegador.
/// No hay base de datos detrás: el servicio escribe en la sesión de la petición y lo
/// que se escriba ahí muere cuando muere esa sesión. Los tres POST cierran con el
/// patrón Post-Redirect-Get y el mensaje viaja en TempData.
/// </summary>
/// <param name="carrito">Carrito en sesión.</param>
/// <param name="servicio">Catálogo: sirve para mirar si el producto existe antes de añadirlo.</param>
public class CarritoController(ICartService carrito, IProductService servicio) : Controller
{
    /// <summary>
    /// Vista del carrito con sus líneas.
    /// </summary>
    /// <returns>Vista con las líneas que hay ahora en la sesión.</returns>
    [HttpGet]
    public IActionResult Index() => View(carrito.GetLines());

    /// <summary>
    /// Añade una unidad del producto. En el formulario solo viaja el identificador:
    /// el precio lo manda el servidor, que es quien lo lee del catálogo.
    /// </summary>
    /// <param name="id">Identificador del producto que se añade.</param>
    /// <returns>Redirección al carrito con el aviso en TempData.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anadir(long id)
    {
        var producto = await servicio.GetByIdAsync(id);
        if (producto is null)
        {
            TempData["Error"] = "El producto que intentabas añadir ya no existe";
            return RedirectToAction(nameof(ProductosController.Index), "Productos");
        }

        var linea = carrito.Add(producto);
        TempData["Exito"] = $"\"{linea.Nombre}\" se ha añadido al carrito";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Quita la línea entera del producto indicado.
    /// </summary>
    /// <param name="id">Identificador del producto que se quita.</param>
    /// <returns>Redirección al carrito con el aviso en TempData.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Quitar(long id)
    {
        var quitada = carrito.Remove(id);

        TempData[quitada ? "Exito" : "Error"] = quitada
            ? "Producto retirado del carrito"
            : "Ese producto ya no estaba en el carrito";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Vacía el carrito entero: borra la clave de la sesión.
    /// </summary>
    /// <returns>Redirección al carrito con el aviso en TempData.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Vaciar()
    {
        carrito.Clear();
        TempData["Exito"] = "Carrito vaciado";
        return RedirectToAction(nameof(Index));
    }
}
