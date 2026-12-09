using ProductosWeb.Shared.Dtos;
using ProductosWeb.Shared.Models.Cart;

namespace ProductosWeb.Shared.Services.Cart;

/// <summary>
/// Carrito mínimo guardado en la sesión del navegador.
/// No hay base de datos detrás: cada visitante lleva su propia sesión y lo que se
/// escriba en ella muere cuando muere esa sesión.
/// </summary>
public interface ICartService
{
    /// <summary>
    /// Líneas que hay ahora en el carrito; vacío si es la primera visita.
    /// </summary>
    /// <returns>Las líneas del carrito.</returns>
    IReadOnlyList<CartLine> GetLines();

    /// <summary>
    /// Añade una unidad del producto; si ya estaba, sube la cantidad en vez de repetir la línea.
    /// </summary>
    /// <param name="producto">Producto que se añade, con su precio del momento.</param>
    /// <returns>La línea resultante, con la cantidad actualizada.</returns>
    CartLine Add(ProductDto producto);

    /// <summary>
    /// Quita la línea entera del producto indicado.
    /// </summary>
    /// <param name="productoId">Identificador del producto.</param>
    /// <returns>true si había una línea; false si no estaba en el carrito.</returns>
    bool Remove(long productoId);

    /// <summary>
    /// Vacía el carrito entero.
    /// </summary>
    void Clear();

    /// <summary>
    /// Suma de unidades de todas las líneas, para el contador del layout.
    /// </summary>
    int TotalUnits { get; }
}
