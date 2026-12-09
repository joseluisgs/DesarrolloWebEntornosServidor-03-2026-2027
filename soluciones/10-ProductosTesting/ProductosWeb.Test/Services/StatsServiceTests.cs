using System.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ProductosWeb.Shared.Infrastructures;
using ProductosWeb.Shared.Services.Stats;

namespace ProductosWeb.Test.Services;

/// <summary>
/// Tests del servicio de estadísticas con caché en memoria.
/// Se usa un MemoryCache REAL (no un simulacro): lo que se comprueba es justo lo que
/// enseña el punto 21.2.1, que dos peticiones hacen un solo cálculo y que, pasada la
/// caducidad, el cálculo vuelve a ejecutarse.
/// </summary>
[TestFixture]
public class StatsServiceTests
{
    private StatsService _servicio = null!;

    [SetUp]
    public void SetUp()
    {
        // El almacén es el mismo tipo que registra CacheConfig en la aplicación.
        var cache = new MemoryCache(new MemoryCacheOptions());
        _servicio = new StatsService(cache);
    }

    [Test]
    public async Task GetStatsLineAsync_PrimeraPeticion_CuentaUnPeticionYUnCalculo()
    {
        // Act
        var linea = await _servicio.GetStatsLineAsync();

        // Assert
        linea.Should().Be("peticion 1 | calculos: 1 | valor: calculo 1");
    }

    [Test]
    public async Task GetStatsLineAsync_SegundaPeticion_SubeElContadorPeroNoRepiteElCalculo()
    {
        // Arrange: la primera llamada llena la caché con su cálculo de 200 ms.
        var cronometro = Stopwatch.StartNew();
        var primera = await _servicio.GetStatsLineAsync();
        var duracionPrimera = cronometro.Elapsed;

        // Act
        cronometro.Restart();
        var segunda = await _servicio.GetStatsLineAsync();
        var duracionSegunda = cronometro.Elapsed;

        // Assert: el número de peticiones sube y el de cálculos se queda; además, la
        // segunda vuelta ni siquiera espera el cálculo caro (200 ms simulados).
        primera.Should().Be("peticion 1 | calculos: 1 | valor: calculo 1");
        segunda.Should().Be("peticion 2 | calculos: 1 | valor: calculo 1");
        duracionPrimera.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(190));
        duracionSegunda.Should().BeLessThan(TimeSpan.FromMilliseconds(150));
    }

    [Test]
    public async Task GetStatsLineAsync_TrasCaducar_VuelveACalcular()
    {
        // Arrange
        await _servicio.GetStatsLineAsync();

        // Act: se espera a que pase la caducidad de 10 segundos de la entrada.
        await Task.Delay(TimeSpan.FromSeconds(10.5));
        var linea = await _servicio.GetStatsLineAsync();

        // Assert: la caché caducó, así que el cálculo se repite.
        linea.Should().Be("peticion 2 | calculos: 2 | valor: calculo 2");
    }

    [Test]
    public void ServicesConfig_RegistraEstadisticasComoSingleton()
    {
        // Arrange: el contador de peticiones solo tiene sentido si sobrevive a la
        // petición que lo incrementa; con un servicio por petición siempre diría "1".
        var servicios = new ServiceCollection();
        servicios.AddCaching();
        servicios.AddServices();

        using var proveedor = servicios.BuildServiceProvider();
        using var ambito1 = proveedor.CreateScope();
        using var ambito2 = proveedor.CreateScope();

        // Act
        var uno = ambito1.ServiceProvider.GetRequiredService<IStatsService>();
        var dos = ambito2.ServiceProvider.GetRequiredService<IStatsService>();

        // Assert: dos ámbitos distintos, la misma instancia.
        uno.Should().BeSameAs(dos);
    }
}
