using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using ProductosWeb.Shared.Dtos;
using ProductosWeb.Shared.Extensions;
using ProductosWeb.Shared.Services;

namespace ProductosWeb.RazorPages.Pages.Productos;

/// <summary>
/// Página del catálogo.
/// En Razor Pages la lógica de la vista vive en el PageModel, en el mismo fichero .cs,
/// y no en un controlador separado: cada página es una unidad autónoma.
/// Aquí conviven el listado, el handler de borrado y la lectura de la cookie de
/// preferencia, que decide si el catálogo se pinta como tabla o como fichas.
/// La política <c>productos</c> de caché de salida cubre la página entera: el GET del
/// listado se guarda durante un minuto y el POST de borrado, que no es GET, pasa de
/// largo; además, cada borrado real vacía la etiqueta.
/// </summary>
/// <param name="servicio">Catálogo de productos.</param>
/// <param name="cacheSalida">Almacén de la caché de salida para vaciar el catálogo.</param>
[OutputCache(PolicyName = "productos")]
public class IndexModel(IProductService servicio, IOutputCacheStore cacheSalida) : PageModel
{
    /// <summary>Lista de productos que la vista pinta en la tabla o en las fichas.</summary>
    public IReadOnlyList<ProductDto> Productos { get; private set; } = [];

    /// <summary>
    /// Carga el catálogo completo y reparte los datos sueltos de la vista.
    /// TempData ya lo prepara el middleware para esta petición. En el PageModel no
    /// existe ViewBag (escribirlo aquí no compila: error CS0103), así que todo entra
    /// por ViewData y la vista puede leerlo por la puerta que quiera.
    /// </summary>
    /// <returns>Tarea asíncrona.</returns>
    public async Task OnGetAsync()
    {
        Productos = await servicio.GetAllAsync();

        ViewData["ModoVista"] = ViewPreference.Read(Request);
        ViewData["TotalProductos"] = Productos.Count;
    }

    /// <summary>
    /// Elimina un producto. El nombre del método es el valor de asp-page-handler en la vista:
    /// el form Tag Helper arma la URL /Productos/Index?handler=Eliminar&amp;id=3.
    /// </summary>
    /// <param name="id">Identificador del producto a eliminar.</param>
    /// <returns>Redirect al listado con el mensaje correspondiente.</returns>
    public async Task<IActionResult> OnPostEliminarAsync(long id)
    {
        var eliminado = await servicio.DeleteAsync(id);

        // Solo lo que cambió los datos vacía la caché: si el producto no existía,
        // el listado guardado sigue siendo fiel a la realidad.
        if (eliminado)
        {
            await cacheSalida.EvictByTagAsync("productos", default);
        }

        TempData[eliminado ? "Exito" : "Error"] = eliminado
            ? "Producto eliminado correctamente"
            : "El producto que intentabas eliminar ya no existe";

        return RedirectToPage();
    }
}
