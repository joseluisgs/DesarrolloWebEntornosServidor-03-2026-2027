using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ProductosWeb.Shared.Infrastructures;

namespace ProductosWeb.Test.Config;

/// <summary>
/// Tests del concern de caché en memoria.
/// IMemoryCache es el almacén rápido del punto 21.2.1: el test solo comprueba que el
/// contenedor sabe entregarlo, que es lo que necesita el servicio de estadísticas.
/// </summary>
[TestFixture]
public class CacheConfigTests
{
    [Test]
    public void AddCaching_RegistraIMemoryCacheEnElContenedor()
    {
        // Arrange
        var servicios = new ServiceCollection();
        servicios.AddCaching();

        // Act
        using var proveedor = servicios.BuildServiceProvider();
        var cache = proveedor.GetService<IMemoryCache>();

        // Assert
        cache.Should().NotBeNull();
    }
}
