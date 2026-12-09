using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace ProductosWeb.Shared.Extensions;

/// <summary>
/// Métodos de extensión para escribir y leer objetos completos en la sesión.
/// La sesión solo almacena cadenas, así que cualquier lista pasa por JSON:
/// un solo objeto, un solo paso de ida y vuelta.
/// </summary>
public static class SessionExtensions
{
    /// <summary>
    /// Serializa el valor a JSON y lo guarda en la sesión bajo la clave indicada.
    /// </summary>
    /// <typeparam name="T">Tipo del objeto que se guarda.</typeparam>
    /// <param name="session">Sesión de la petición en curso.</param>
    /// <param name="clave">Clave bajo la que se guarda.</param>
    /// <param name="valor">Objeto completo a serializar.</param>
    public static void SetJson<T>(this ISession session, string clave, T valor) =>
        session.SetString(clave, JsonSerializer.Serialize(valor));

    /// <summary>
    /// Devuelve el objeto deserializado, o el default del tipo si la clave no existe:
    /// la primera visita de cualquier visitante no tiene nada escrito todavía.
    /// </summary>
    /// <typeparam name="T">Tipo esperado del objeto.</typeparam>
    /// <param name="session">Sesión de la petición en curso.</param>
    /// <param name="clave">Clave de la que se lee.</param>
    /// <returns>El objeto deserializado o el default del tipo.</returns>
    public static T? GetJson<T>(this ISession session, string clave)
    {
        var valor = session.GetString(clave);
        return valor == null ? default : JsonSerializer.Deserialize<T>(valor);
    }
}
