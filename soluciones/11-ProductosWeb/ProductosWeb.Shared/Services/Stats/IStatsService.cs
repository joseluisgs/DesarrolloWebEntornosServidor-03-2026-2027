namespace ProductosWeb.Shared.Services.Stats;

/// <summary>
/// Línea de rendimiento del laboratorio del punto 21: cuántas peticiones ha
/// visto el servicio y cuántas veces ha hecho de verdad el cálculo.
/// </summary>
public interface IStatsService
{
    /// <summary>
    /// Devuelve la línea que la vista pinta: <c>peticion N | calculos: M | valor: calculo M</c>.
    /// N sube en cada petición; M solo sube cuando el cálculo vuelve a hacerse,
    /// es decir, cuando la caché está vacía o ha caducado.
    /// </summary>
    /// <returns>La línea de estadísticas.</returns>
    Task<string> GetStatsLineAsync();
}
