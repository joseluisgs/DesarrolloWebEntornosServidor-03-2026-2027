using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ProductosWeb.Shared.Config;
using ProductosWeb.Shared.Infrastructures;

namespace ProductosWeb.Test.Config;

/// <summary>
/// Tests del patrón de opciones: la sección App del JSON se convierte en un objeto tipado
/// que se inyecta, y la validación declarada en OptionsConfig corta el arranque si la
/// clave obligatoria viene vacía. Son los dos lados de la misma moneda del punto 20.
/// </summary>
[TestFixture]
public class AppConfigTests
{
    /// <summary>
    /// Monta un contenedor mínimo con las opciones ligadas a la configuración dada.
    /// </summary>
    /// <param name="pares">Claves y valores de la configuración en memoria.</param>
    /// <returns>Proveedor de servicios con las opciones registradas.</returns>
    private static ServiceProvider Contenedor(IDictionary<string, string?> pares)
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(pares)
            .Build();

        var servicios = new ServiceCollection();
        servicios.AddAppOptions(configuracion);
        return servicios.BuildServiceProvider();
    }

    [TestFixture]
    public class CasosValidos
    {
        [Test]
        public void SeccionApp_ConLosTresValores_SeConvierteEnAppConfig()
        {
            // Arrange
            using var proveedor = Contenedor(new Dictionary<string, string?>
            {
                ["App:Mensaje"] = "MENSAJE-DEV",
                ["App:Version"] = "1.0.0",
                ["App:Datos"] = "memoria"
            });

            // Act
            var opciones = proveedor.GetRequiredService<IOptions<AppConfig>>().Value;

            // Assert
            opciones.Mensaje.Should().Be("MENSAJE-DEV");
            opciones.Version.Should().Be("1.0.0");
            opciones.Datos.Should().Be("memoria");
        }

        [Test]
        public void SeccionApp_SoloRedefineElMensaje_LosDemasValoresConservanElBase()
        {
            // Arrange: como appsettings.Development.json, que solo trae el mensaje
            using var proveedor = Contenedor(new Dictionary<string, string?>
            {
                ["App:Mensaje"] = "MENSAJE-DEV",
                ["App:Version"] = "1.0.0"
            });

            // Act
            var opciones = proveedor.GetRequiredService<IOptions<AppConfig>>().Value;

            // Assert: la superposición es clave a clave, no fichero a fichero
            opciones.Mensaje.Should().Be("MENSAJE-DEV");
            opciones.Version.Should().Be("1.0.0");
            opciones.Datos.Should().BeEmpty();
        }

        [Test]
        public void SeccionStorage_ConLosLimites_TraeRutaTechoYExtensiones()
        {
            // Arrange
            using var proveedor = Contenedor(new Dictionary<string, string?>
            {
                ["Storage:UploadPath"] = "uploads",
                ["Storage:MaxFileSize"] = "1048576",
                ["Storage:AllowedExtensions:0"] = ".jpg",
                ["Storage:AllowedExtensions:1"] = ".png"
            });

            // Act
            var opciones = proveedor.GetRequiredService<IOptions<StorageConfig>>().Value;

            // Assert
            opciones.UploadPath.Should().Be("uploads");
            opciones.MaxFileSize.Should().Be(1048576);
            opciones.AllowedExtensions.Should().BeEquivalentTo([".jpg", ".png"]);
        }
    }

    [TestFixture]
    public class CasosInvalidos
    {
        [Test]
        public void SeccionApp_SinMensaje_LanzaOptionsValidationException()
        {
            // Arrange: una sección App olvidada en todos los ficheros
            using var proveedor = Contenedor(new Dictionary<string, string?>());

            // Act
            var accion = () => _ = proveedor.GetRequiredService<IOptions<AppConfig>>().Value;

            // Assert
            var excepcion = accion.Should().Throw<OptionsValidationException>().Which;
            excepcion.Failures.Should().Contain(mensaje => mensaje.Contains("App:Mensaje"));
        }

        [Test]
        public void SeccionStorage_ConTechoCero_LanzaOptionsValidationException()
        {
            // Arrange
            using var proveedor = Contenedor(new Dictionary<string, string?>
            {
                ["Storage:MaxFileSize"] = "0"
            });

            // Act
            var accion = () => _ = proveedor.GetRequiredService<IOptions<StorageConfig>>().Value;

            // Assert
            var excepcion = accion.Should().Throw<OptionsValidationException>().Which;
            excepcion.Failures.Should().Contain(m => m.Contains("Storage:MaxFileSize"));
        }
    }
}
