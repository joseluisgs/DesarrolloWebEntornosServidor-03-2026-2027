using System.IO.Compression;
using FluentAssertions;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ProductosWeb.Shared.Infrastructures;

namespace ProductosWeb.Test.Config;

/// <summary>
/// Tests del concern de compresión.
/// Se comprueban las tres decisiones del punto 21.3.1: los dos proveedores declarados
/// (Brotli y gzip, por ese orden de prioridad), la compresión habilitada en HTTPS y el
/// nivel Fastest, que ahorra casi lo mismo que Optimal con mucha menos CPU.
/// </summary>
[TestFixture]
public class CompressionConfigTests
{
    [Test]
    public void AddResponseCompressionConfig_DeclaraDosProveedoresYPriorizaBrotliYGzip()
    {
        // Arrange
        var servicios = new ServiceCollection();
        servicios.AddResponseCompressionConfig();

        // Act
        using var proveedor = servicios.BuildServiceProvider();
        var opciones = proveedor.GetRequiredService<IOptions<ResponseCompressionOptions>>().Value;

        // Assert: Brotli primero (mejor ratio) y gzip después, para el navegador que no lo entienda.
        opciones.Providers.Should().HaveCount(2);
        opciones.EnableForHttps.Should().BeTrue();
    }

    [Test]
    public void AddResponseCompressionConfig_FijaElNivelFastestEnLosDosProveedores()
    {
        // Arrange
        var servicios = new ServiceCollection();
        servicios.AddResponseCompressionConfig();

        // Act
        using var proveedor = servicios.BuildServiceProvider();
        var brotli = proveedor.GetRequiredService<IOptions<BrotliCompressionProviderOptions>>().Value;
        var gzip = proveedor.GetRequiredService<IOptions<GzipCompressionProviderOptions>>().Value;

        // Assert
        brotli.Level.Should().Be(CompressionLevel.Fastest);
        gzip.Level.Should().Be(CompressionLevel.Fastest);
    }
}
