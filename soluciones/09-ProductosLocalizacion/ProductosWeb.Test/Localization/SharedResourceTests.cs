using System.Globalization;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NUnit.Framework;
using MvcShared = ProductosWeb.Mvc.SharedResource;
using RpShared = ProductosWeb.RazorPages.SharedResource;

namespace ProductosWeb.Test.Localization;

/// <summary>
/// Tests de los ficheros .resx de las DOS visiones, con el localizador REAL de la casa.
/// No hay doble ni truco: se monta el contenedor con AddLocalization y se pide el
/// localizador de la clase marcadora, que es el mismo camino que recorre la aplicación
/// en cada petición. Si aquí sale "Hello", el satélite en-US del ensamblado se está
/// cargando de verdad.
/// </summary>
[TestFixture]
public class SharedResourceTests
{
    private static ServiceProvider Contenedor()
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddLocalization();

        return servicios.BuildServiceProvider();
    }

    /// <summary>
    /// Cambia la cultura de interfaz, ejecuta la comprobación y la devuelve al salir,
    /// para que una prueba no se coma la que viene después.
    /// </summary>
    /// <param name="nombre">Cultura, por ejemplo es-ES o en-US.</param>
    /// <param name="comprobacion">Lo que se comprueba dentro de esa cultura.</param>
    private static void ConCultura(string nombre, Action comprobacion)
    {
        var anterior = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(nombre);
            comprobacion();
        }
        finally
        {
            CultureInfo.CurrentUICulture = anterior;
        }
    }

    [Test]
    public void Saludo_VisionMvc_DevuelveElTextoDelIdioma()
    {
        using var proveedor = Contenedor();
        var localizador = proveedor.GetRequiredService<IStringLocalizerFactory>()
            .Create(typeof(MvcShared));

        ConCultura("es-ES", () => localizador["Saludo"].Value.Should().Be("Hola"));
        ConCultura("en-US", () => localizador["Saludo"].Value.Should().Be("Hello"));
    }

    [Test]
    public void Saludo_VisionRazorPages_TieneSuPropioSatelite()
    {
        using var proveedor = Contenedor();
        var localizador = proveedor.GetRequiredService<IStringLocalizerFactory>()
            .Create(typeof(RpShared));

        ConCultura("es-ES", () => localizador["Saludo"].Value.Should().Be("Hola"));
        ConCultura("en-US", () => localizador["Saludo"].Value.Should().Be("Hello"));
    }

    [Test]
    public void ClaveDeDataAnnotations_SegunElIdioma()
    {
        // Arrange: los ErrorMessage del ViewModel son claves cortas; el texto largo
        // está en el recurso.
        using var proveedor = Contenedor();
        var localizador = proveedor.GetRequiredService<IStringLocalizerFactory>()
            .Create(typeof(MvcShared));

        // Act y Assert
        ConCultura("es-ES", () =>
            localizador["ErrorNombreRequerido"].Value.Should().Be("El nombre del producto es obligatorio"));
        ConCultura("en-US", () =>
            localizador["ErrorNombreRequerido"].Value.Should().Be("The product name is required"));
    }

    [Test]
    public void FraseDeFluentValidation_UsaLaPropiaFraseComoClave()
    {
        // Arrange: en el validador el mensaje es literal; aquí se busca esa misma frase.
        using var proveedor = Contenedor();
        var localizador = proveedor.GetRequiredService<IStringLocalizerFactory>()
            .Create(typeof(MvcShared));

        // Act y Assert
        ConCultura("es-ES", () =>
            localizador["El precio debe ser mayor que cero"].Value.Should().Be("El precio debe ser mayor que cero"));
        ConCultura("en-US", () =>
            localizador["El precio debe ser mayor que cero"].Value.Should().Be("The price must be greater than zero"));
    }

    [Test]
    public void MensajeConHueco_FormateaConElValorRecibido()
    {
        // Arrange: "{0} productos" y "{0} uds." llevan argumento.
        using var proveedor = Contenedor();
        var localizador = proveedor.GetRequiredService<IStringLocalizerFactory>()
            .Create(typeof(MvcShared));

        // Act y Assert
        ConCultura("es-ES", () =>
            localizador["{0} productos", 3].Value.Should().Be("3 productos"));
        ConCultura("en-US", () =>
            localizador["{0} productos", 3].Value.Should().Be("3 products"));
        ConCultura("en-US", () =>
            localizador["{0} uds.", 7].Value.Should().Be("7 pcs."));
    }

    [Test]
    public void NombreDelEnum_FiltradoComoClave()
    {
        // Arrange: el desplegable de categorías busca el nombre del valor del enum.
        using var proveedor = Contenedor();
        var localizador = proveedor.GetRequiredService<IStringLocalizerFactory>()
            .Create(typeof(RpShared));

        // Act y Assert
        ConCultura("es-ES", () =>
            localizador["Accesorios"].Value.Should().Be("Accesorios"));
        ConCultura("en-US", () =>
            localizador["Accesorios"].Value.Should().Be("Accessories"));
    }

    [Test]
    public void ClaveQueNoExiste_DevuelveLaPropiaClave()
    {
        // Arrange: el buscador nunca tira la página abajo por una clave desconocida.
        using var proveedor = Contenedor();
        var localizador = proveedor.GetRequiredService<IStringLocalizerFactory>()
            .Create(typeof(MvcShared));

        // Act
        var resultado = localizador["ClaveQueNoExiste"];

        // Assert: devuelve la clave y lo dice con ResourceNotFound.
        resultado.Value.Should().Be("ClaveQueNoExiste");
        resultado.ResourceNotFound.Should().BeTrue();
    }

    [Test]
    public void LosDosRecursos_TraenLasMismasClaves()
    {
        // Arrange: las dos visiones comparten el diseño del recurso, aunque cada una
        // tiene su fichero en su ensamblado. La enumeración se hace sobre la cultura
        // NEUTRA: GetAllStrings pide el fichero de la cultura exacta, y es-ES no tiene
        // el suyo (su texto vive en el neutro, que es donde acaba la búsqueda).
        using var proveedor = Contenedor();
        var factory = proveedor.GetRequiredService<IStringLocalizerFactory>();

        // Act
        var clavesMvc = ClavesDe(factory, typeof(MvcShared));
        var clavesRp = ClavesDe(factory, typeof(RpShared));

        // Assert
        clavesMvc.Should().BeEquivalentTo(clavesRp);
        clavesMvc.Should().Contain("Saludo");
        clavesMvc.Should().Contain("Catálogo de productos");
    }

    /// <summary>
    /// Lista las claves del recurso de un tipo, con la cultura neutra para que la
    /// enumeración lea el fichero base.
    /// </summary>
    /// <param name="factory">Fábrica de localizadores del contenedor.</param>
    /// <param name="tipo">Clase marcadora del recurso.</param>
    /// <returns>Conjunto de claves declaradas en el .resx neutro.</returns>
    private static HashSet<string> ClavesDe(IStringLocalizerFactory factory, Type tipo)
    {
        var anterior = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            return factory.Create(tipo)
                .GetAllStrings(includeParentCultures: false)
                .Select(s => s.Name)
                .ToHashSet();
        }
        finally
        {
            CultureInfo.CurrentUICulture = anterior;
        }
    }
}
