using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace ProductosWeb.Test.E2E.Mvc;

/// <summary>
/// Pruebas de extremo a extremo de la visión MVC: Playwright abre Chromium real,
/// va a la aplicación corriendo en su puerto y comprueba lo que hay en las vistas.
/// Antes de lanzar <c>dotnet test</c> hay que tener la aplicación levantada:
/// <c>dotnet run --project ProductosWeb.Mvc</c> (puerto 5097).
/// Cada prueba trabaja con su propio contexto de navegador: sin cookies de las
/// otras, sin sesión compartida y con el carrito siempre vacío.
/// </summary>
[TestFixture]
public class MvcPlaywrightTests : PageTest
{
    private const string Url = "http://localhost:5097";

    [Test]
    public async Task Portada_Carga_MuestraElSaludoEnEspañol()
    {
        // Arrange: la query ?lang fija la cultura de la petición, así que la
        // prueba sale igual en cualquier equipo, sea cual sea su idioma
        await Page.GotoAsync($"{Url}/?lang=es-ES");

        // Assert
        await Expect(Page.Locator("#saludo")).ToBeVisibleAsync();
        await Expect(Page.Locator("#cultura")).ToHaveTextAsync("es-ES");
    }

    [Test]
    public async Task Catalogo_EnseñaLaTablaConLosProductosSembrados()
    {
        // Arrange
        await Page.GotoAsync($"{Url}/Productos");

        // Assert
        await Expect(Page.Locator("[data-testid='tabla-productos']")).ToBeVisibleAsync();

        // El catálogo viene sembrado con cinco productos; si el flujo de alta ya
        // ha pasado en esta misma sesión, las filas pueden ser más
        var filas = await Page.Locator("[data-testid='fila-producto']").CountAsync();
        filas.Should().BeGreaterThanOrEqualTo(3, "el catálogo sembrado trae cinco productos");
    }

    [Test]
    public async Task Alta_FlujoCompleto_CreaElProductoConElPrecioEnPunto()
    {
        // Arrange: el precio se escribe con punto; el enlazador decimal propio lo
        // lee con CultureInfo.InvariantCulture, igual en este equipo que en otro
        await Page.GotoAsync($"{Url}/Productos/Crear");
        var nombre = $"Producto E2E {Guid.NewGuid():N}";

        await Page.Locator("[data-testid='nombre']").FillAsync(nombre);
        await Page.Locator("[data-testid='descripcion']").FillAsync("Alta completa desde Playwright");
        await Page.Locator("[data-testid='precio']").FillAsync("3.50");
        await Page.Locator("[data-testid='stock']").FillAsync("5");
        await Page.Locator("[data-testid='anio']").FillAsync("2026");

        // Act: el alta cierra con Post-Redirect-Get: el navegador aterriza en el catálogo
        await Page.Locator("[data-testid='boton-guardar']").ClickAsync();
        await Page.WaitForURLAsync("**/Productos");

        // Assert
        await Expect(Page.Locator("[data-testid='mensaje-exito']")).ToBeVisibleAsync();

        var fila = Page.Locator("[data-testid='fila-producto']").Filter(new() { HasText = nombre });
        await Expect(fila).ToBeVisibleAsync();

        // El precio pintado en la tabla depende de la cultura de la petición:
        // coma en es-ES, punto en en-US; el valor tiene que ser 3,50 en cualquier caso
        await Expect(fila).ToContainTextAsync(new Regex(@"3[.,]50"));
    }

    [Test]
    public async Task Carrito_Anadir_FlujoCompleto_MuestraLaLineaYElTotal()
    {
        // Arrange: el carrito empieza vacío porque cada prueba lleva su contexto
        await Page.GotoAsync($"{Url}/Productos");
        await Expect(Page.Locator("[data-testid='tabla-productos']")).ToBeVisibleAsync();

        // Act: el primer botón "Añadir al carrito" de la tabla
        await Page.Locator("[data-testid^='anadir-carrito-']").First.ClickAsync();
        await Page.WaitForURLAsync("**/Carrito");

        // Assert
        await Expect(Page.Locator("[data-testid='tabla-carrito']")).ToBeVisibleAsync();

        var lineas = await Page.Locator("[data-testid='linea-carrito']").CountAsync();
        lineas.Should().BeGreaterThan(0, "la línea añadida tiene que aparecer en el carrito");

        await Expect(Page.Locator("[data-testid='total-carrito']")).ToContainTextAsync("Total:");
    }

    [Test]
    public async Task RutaInexistente_Devuelve404()
    {
        // Act
        var respuesta = await Page.GotoAsync($"{Url}/ruta-que-no-existe");

        // Assert
        respuesta.Should().NotBeNull();
        respuesta!.Status.Should().Be(404);
    }
}
