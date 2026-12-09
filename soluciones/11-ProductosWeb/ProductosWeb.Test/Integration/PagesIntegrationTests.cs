using System.Net;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace ProductosWeb.Test.Integration;

/// <summary>
/// Pruebas de integración de la visión Razor Pages: la misma batería que en MVC,
/// montando la otra aplicación con WebApplicationFactory. Los dos fixtures son
/// simétricos a propósito: el comportamiento que se comprueba es idéntico en las
/// dos visiones; solo cambia la ruta de cada vista y el nombre de los campos.
/// </summary>
[TestFixture]
public class PagesIntegrationTests
{
    private WebApplicationFactory<ProductosWeb.RazorPages.Pages.IndexModel> _fabrica = null!;
    private HttpClient _cliente = null!;
    private string _rutaBaseDeDatos = null!;

    /// <summary>
    /// Arranca la aplicación de páginas una sola vez para todo el fixture, con su
    /// propia base de datos temporal separada de la de la visión MVC.
    /// </summary>
    [OneTimeSetUp]
    public void SetUp()
    {
        _rutaBaseDeDatos = Path.Combine(
            Path.GetTempPath(), $"productos-integracion-pages-{Guid.NewGuid():N}.db");

        _fabrica = new WebApplicationFactory<ProductosWeb.RazorPages.Pages.IndexModel>()
            .WithWebHostBuilder(builder =>
                builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_rutaBaseDeDatos}"));

        _cliente = _fabrica.CreateClient();
    }

    /// <summary>
    /// Cierra el servidor de pruebas y borra el fichero temporal, que no puede
    /// eliminarse mientras el pool de SQLite mantenga abiertas sus conexiones.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _cliente.Dispose();
        _fabrica.Dispose();

        SqliteConnection.ClearAllPools();

        foreach (var ruta in new[] { _rutaBaseDeDatos, _rutaBaseDeDatos + "-wal", _rutaBaseDeDatos + "-shm" })
        {
            if (File.Exists(ruta))
            {
                File.Delete(ruta);
            }
        }
    }

    [Test]
    public async Task Portada_Responde200_MuestraElSaludo()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await respuesta.Content.ReadAsStringAsync();
        html.Should().Contain("id=\"saludo\"");
    }

    [Test]
    public async Task Catalogo_Responde200_EnseñaLaTablaDeProductos()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/Productos");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await respuesta.Content.ReadAsStringAsync();
        html.Should().Contain("data-testid=\"tabla-productos\"");
        html.Should().Contain("data-testid=\"fila-producto\"");
    }

    [Test]
    public async Task AnadirAlCarrito_SinTokenAntifalsificacion_Devuelve400()
    {
        // Arrange: el handler Anadir de la página del carrito, sin el campo oculto del token
        var datos = new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = "1" });

        // Act
        var respuesta = await _cliente.PostAsync("/Carrito?handler=Anadir&id=1", datos);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Crear_ConDatosInvalidos_DevuelveElResumenDeErrores()
    {
        // Arrange: el formulario real con su token; en páginas los campos llevan el
        // prefijo Formulario, que es el nombre de la propiedad enlazada
        var formulario = await _cliente.GetStringAsync("/Productos/Crear");
        var datos = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ExtraerToken(formulario),
            ["Formulario.Nombre"] = string.Empty,
            ["Formulario.Descripcion"] = string.Empty,
            ["Formulario.Precio"] = string.Empty,
            ["Formulario.Stock"] = "10",
            ["Formulario.Anio"] = "0",
            ["Formulario.Categoria"] = "Smartphones",
            ["Formulario.EsNovedad"] = "false"
        };

        // Act: sin redirección: la página vuelve con el ModelState marcado
        var respuesta = await _cliente.PostAsync("/Productos/Crear", new FormUrlEncodedContent(datos));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await respuesta.Content.ReadAsStringAsync();
        html.Should().Contain("validation-summary-errors");
        html.Should().Contain("<ul>");
    }

    [Test]
    public async Task Crear_ConPrecioEnPunto_CreaElProductoConElPrecioCorrecto()
    {
        // Arrange: el precio llega con punto; el enlazador propio lo lee con
        // CultureInfo.InvariantCulture y el resultado es el mismo en cualquier equipo
        var formulario = await _cliente.GetStringAsync("/Productos/Crear");
        var nombre = $"Producto integración {Guid.NewGuid():N}";
        var datos = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ExtraerToken(formulario),
            ["Formulario.Nombre"] = nombre,
            ["Formulario.Descripcion"] = "Alta desde los tests de integración",
            ["Formulario.Precio"] = "3.50",
            ["Formulario.Stock"] = "5",
            ["Formulario.Anio"] = "2026",
            ["Formulario.Categoria"] = "Smartphones",
            ["Formulario.EsNovedad"] = "false"
        };

        // Act: el alta cierra con Post-Redirect-Get; el cliente sigue la redirección solo
        var respuesta = await _cliente.PostAsync("/Productos/Crear", new FormUrlEncodedContent(datos));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        respuesta.RequestMessage!.RequestUri!.AbsolutePath.Should().Be("/Productos");

        // El HTML codifica los acentos (&#xF3; por la ó): se descodifica antes de
        // comparar, igual que haría el navegador al pintar la vista
        var html = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());
        html.Should().Contain(nombre);
        html.Should().Contain("3,50");
    }

    [Test]
    public async Task BaseDeDatosTemporal_LaFabricaUsaSuPropioFichero()
    {
        // Arrange: una petición para tener la aplicación arrancada si aún no lo estaba
        await _cliente.GetAsync("/");

        // Assert
        File.Exists(_rutaBaseDeDatos).Should().BeTrue(
            "la fábrica debe trabajar sobre su propia base de datos temporal");
    }

    /// <summary>
    /// Saca el token antifalsificación que el form Tag Helper escribe en el formulario.
    /// El orden de los atributos del input puede variar, así que se prueban las dos formas.
    /// </summary>
    /// <param name="html">HTML del formulario.</param>
    /// <returns>El token.</returns>
    private static string ExtraerToken(string html)
    {
        var coincidencia = Regex.Match(
            html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

        if (!coincidencia.Success)
        {
            coincidencia = Regex.Match(
                html, "value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");
        }

        coincidencia.Success.Should().BeTrue("el formulario debe llevar el token antifalsificación");
        return coincidencia.Groups[1].Value;
    }
}
