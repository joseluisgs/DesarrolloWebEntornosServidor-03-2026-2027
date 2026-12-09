using Microsoft.Extensions.Caching.Memory;

namespace ProductosWeb.Shared.Services.Stats;

/// <summary>
/// Servicio con caché en memoria: un cálculo lento que se ejecuta una vez cada
/// caducidad, y un contador de peticiones que NO se cachea y por eso sube siempre.
/// Los dos números de la línea son la demostración del punto 21.2.1: dos
/// peticiones, un solo cálculo.
/// </summary>
/// <param name="cache">Almacén en memoria del proceso, registrado por CacheConfig.</param>
public sealed class StatsService(IMemoryCache cache) : IStatsService
{
    /// <summary>Clave del cálculo en la caché.</summary>
    private const string CacheKey = "estadisticas";

    /// <summary>
    /// Caducidad del cálculo. Sin ella el valor se quedaría de por vida y, la
    /// primera vez que el mundo cambiara, la caché empezaría a mentir.
    /// </summary>
    private static readonly TimeSpan Caducidad = TimeSpan.FromSeconds(10);

    /// <summary>Duración simulada del cálculo caro, para que se note en los tiempos.</summary>
    private static readonly TimeSpan DuracionCalculo = TimeSpan.FromMilliseconds(200);

    /// <summary>Contador de peticiones: vive fuera de la caché, así que sube siempre.</summary>
    private int _peticiones;

    /// <summary>Contador de cálculos reales: solo lo toca el factory cuando la clave no está.</summary>
    private int _calculos;

    /// <inheritdoc />
    public async Task<string> GetStatsLineAsync()
    {
        var peticion = Interlocked.Increment(ref _peticiones);

        // GetOrCreateAsync solo ejecuta el cálculo cuando la clave no está en la
        // caché: la segunda petición entra, no calcula y se lleva el mismo valor.
        var calculos = await cache.GetOrCreateAsync(CacheKey, async entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = Caducidad;

            // El "calculo lento" del laboratorio: aquí iría la consulta pesada.
            await Task.Delay(DuracionCalculo);

            return Interlocked.Increment(ref _calculos);
        });

        return $"peticion {peticion} | calculos: {calculos} | valor: calculo {calculos}";
    }
}
