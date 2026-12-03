using Microsoft.AspNetCore.Http;
using ProductosWeb.Shared.Dtos;
using ProductosWeb.Shared.Extensions;
using ProductosWeb.Shared.Models.Cart;

namespace ProductosWeb.Shared.Services.Cart;

/// <summary>
/// Carrito sobre <c>ISession</c>.
/// La sesión se pide al contexto HTTP (HttpContext.Session), igual que en las dos
/// visiones, y el contenido viaja serializado con los métodos SetJson y GetJson:
/// un solo objeto, un solo paso de ida y vuelta.
/// </summary>
/// <param name="accessor">Acceso al contexto HTTP de la petición en curso.</param>
public class CartService(IHttpContextAccessor accessor) : ICartService
{
    /// <summary>Clave de la sesión donde vive la lista de líneas.</summary>
    private const string CartKey = "Carrito";

    /// <summary>
    /// La sesión de la petición en curso. Sin HttpContext no hay carrito: este servicio
    /// solo funciona dentro de una petición con el middleware de sesión configurado.
    /// </summary>
    private ISession Session => accessor.HttpContext?.Session
        ?? throw new InvalidOperationException(
            "No hay HttpContext disponible: el carrito solo existe dentro de una petición con sesión.");

    /// <inheritdoc />
    public IReadOnlyList<CartLine> GetLines() =>
        Session.GetJson<List<CartLine>>(CartKey) ?? [];

    /// <inheritdoc />
    public CartLine Add(ProductDto producto)
    {
        var lineas = GetLines().ToList();
        var existente = lineas.FirstOrDefault(l => l.ProductoId == producto.Id);

        CartLine linea;
        if (existente is null)
        {
            linea = new CartLine(producto.Id, producto.Nombre, producto.Precio, 1);
            lineas.Add(linea);
        }
        else
        {
            // Mismo producto: se sube la cantidad en lugar de repetir la línea.
            linea = existente with { Cantidad = existente.Cantidad + 1 };
            lineas[lineas.IndexOf(existente)] = linea;
        }

        Session.SetJson(CartKey, lineas);
        return linea;
    }

    /// <inheritdoc />
    public bool Remove(long productoId)
    {
        var lineas = GetLines().ToList();
        var quitada = lineas.RemoveAll(l => l.ProductoId == productoId) > 0;

        if (quitada)
        {
            Session.SetJson(CartKey, lineas);
        }

        return quitada;
    }

    /// <inheritdoc />
    public void Clear() => Session.Remove(CartKey);

    /// <inheritdoc />
    public int TotalUnits => GetLines().Sum(l => l.Cantidad);
}
