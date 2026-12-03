namespace ProductosWeb.Shared.Models.Cart;

/// <summary>
/// Línea del carrito: el producto tal y como estaba cuando se añadió.
/// Se guarda una instantánea (nombre y precio del momento) y no solo el identificador,
/// porque el carrito vive en la sesión del navegador y la vista del layout lo pinta en
/// cada petición sin volver a la base de datos.
/// </summary>
/// <param name="ProductoId">Identificador del producto en el catálogo.</param>
/// <param name="Nombre">Nombre del producto en el momento de añadirlo.</param>
/// <param name="Precio">Precio unitario en el momento de añadirlo.</param>
/// <param name="Cantidad">Unidades en el carrito; si se vuelve a añadir, sube.</param>
public record CartLine(long ProductoId, string Nombre, decimal Precio, int Cantidad)
{
    /// <summary>Importe de la línea: precio por cantidad.</summary>
    public decimal Subtotal => Precio * Cantidad;
}
