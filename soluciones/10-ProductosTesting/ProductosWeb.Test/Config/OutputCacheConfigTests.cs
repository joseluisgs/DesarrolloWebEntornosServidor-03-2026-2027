using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ProductosWeb.Shared.Infrastructures;

namespace ProductosWeb.Test.Config;

/// <summary>
/// Tests del concern de caché de salida.
/// En .NET 10 la política nombrada no se puede consultar desde un proveedor de
/// políticas: la resuelve el propio middleware en cada petición. Así que el
/// comportamiento se comprueba montando el conducto real con UseOutputCacheConfig y
/// contando cuántas veces llega la petición al final. Si la caché hace su trabajo,
/// la segunda petición no vuelve a llegar hasta ahí.
/// </summary>
[TestFixture]
public class OutputCacheConfigTests
{
    [Test]
    public void AddOutputCacheConfig_RegistraElAlmacenEnElContenedor()
    {
        // Arrange
        var servicios = new ServiceCollection();
        servicios.AddOutputCacheConfig();

        // Act
        using var proveedor = servicios.BuildServiceProvider();
        var almacen = proveedor.GetService<IOutputCacheStore>();

        // Assert: sin almacén no hay dónde guardar las respuestas.
        almacen.Should().NotBeNull();
    }

    [Test]
    public async Task Listado_DosPeticionesSeguidas_SoloLlegaUnaAlTerminal()
    {
        // Arrange
        using var conducto = new Conducto();

        // Act: la primera petición pinta el listado; la segunda debería salir guardada.
        var primera = await conducto.PeticionAsync();
        var segunda = await conducto.PeticionAsync();

        // Assert: solo la primera llegó al final y la segunda trae la cabecera Age,
        // la marca de que salió de la caché sin volver a pintar nada.
        conducto.LlegadasAlTerminal.Should().Be(1);
        primera.Edad.Should().BeEmpty();
        segunda.Edad.Should().NotBeEmpty();
        segunda.Estado.Should().Be(StatusCodes.Status200OK);
    }

    [Test]
    public async Task Listado_CookiesDistintas_CadaUnaConSuEntrada()
    {
        // Arrange
        using var conducto = new Conducto();

        // Act: dos navegadores distintos y el primero otra vez, con su misma cookie.
        var una = await conducto.PeticionAsync(cookie: "vista=tabla");
        var otra = await conducto.PeticionAsync(cookie: "vista=fichas");
        var otraVez = await conducto.PeticionAsync(cookie: "vista=tabla");

        // Assert: la respuesta del primer navegador no le vale al segundo, porque la
        // variación por Cookie le abre su propia entrada; el primero recupera la suya.
        conducto.LlegadasAlTerminal.Should().Be(2);
        una.Edad.Should().BeEmpty();
        otra.Edad.Should().BeEmpty();
        otraVez.Edad.Should().NotBeEmpty();
    }

    [Test]
    public async Task Listado_CabecerasDeIdiomaDistintas_CadaUnaConSuEntrada()
    {
        // Arrange: sin cookie ninguna, el idioma de la petición solo puede venir en
        // Accept-Language. Si la caché no variara por esa cabecera, el inglés se
        // serviría a quien pide español (y al revés).
        using var conducto = new Conducto();

        // Act: la primera en español, la segunda en inglés y la tercera igual que la primera.
        var enEspanol = await conducto.PeticionAsync(acceptLanguage: "es-ES");
        var enIngles = await conducto.PeticionAsync(acceptLanguage: "en-US");
        var enEspanolOtraVez = await conducto.PeticionAsync(acceptLanguage: "es-ES");

        // Assert: dos llegadas al terminal (una por idioma) y la repetición sale de la caché.
        conducto.LlegadasAlTerminal.Should().Be(2);
        enEspanol.Edad.Should().BeEmpty();
        enIngles.Edad.Should().BeEmpty();
        enEspanolOtraVez.Edad.Should().NotBeEmpty();
    }

    [Test]
    public async Task Post_NuncaSeAlmacena()
    {
        // Arrange: los POST cambian datos; la política por defecto los deja pasar sin cachear.
        using var conducto = new Conducto();

        // Act
        var primera = await conducto.PeticionAsync("POST");
        var segunda = await conducto.PeticionAsync("POST");

        // Assert: las dos llegaron al final y ninguna trae Age.
        conducto.LlegadasAlTerminal.Should().Be(2);
        primera.Edad.Should().BeEmpty();
        segunda.Edad.Should().BeEmpty();
    }

    [Test]
    public async Task RespuestaQueFijaCookies_NoSeAlmacena()
    {
        // Arrange: la política por defecto rechaza guardar cualquier respuesta con
        // Set-Cookie (sesión, preferencias, anti-forgery...), así que el terminal fija
        // una para provocar el rechazo.
        using var conducto = new Conducto(contexto =>
            contexto.Response.Headers.SetCookie = "preferencia_vista=tabla");

        // Act
        await conducto.PeticionAsync();
        await conducto.PeticionAsync();

        // Assert: al no guardarse, la segunda vuelve a trabajar igual que la primera.
        conducto.LlegadasAlTerminal.Should().Be(2);
    }

    [Test]
    public async Task RespuestaQueNoEs200_NoSeAlmacena()
    {
        // Arrange: solo el 200 merece entrar en la caché.
        using var conducto = new Conducto(contexto =>
            contexto.Response.StatusCode = StatusCodes.Status500InternalServerError);

        // Act
        var primera = await conducto.PeticionAsync();
        var segunda = await conducto.PeticionAsync();

        // Assert
        conducto.LlegadasAlTerminal.Should().Be(2);
        primera.Estado.Should().Be(StatusCodes.Status500InternalServerError);
        segunda.Edad.Should().BeEmpty();
    }

    /// <summary>
    /// Conducto de prueba: la caché de salida real con la política productos y un
    /// terminal que cuenta las peticiones que llegan hasta él. Cada conducto trae su
    /// propio contenedor, con su almacén en memoria, para que las pruebas no se mezclen.
    /// </summary>
    private sealed class Conducto : IDisposable
    {
        private readonly ServiceProvider _proveedor;
        private readonly RequestDelegate _conducto;
        private int _llegadas;

        public Conducto(Action<HttpContext>? alTerminal = null)
        {
            var servicios = new ServiceCollection();
            servicios.AddLogging();
            servicios.AddOutputCacheConfig();
            _proveedor = servicios.BuildServiceProvider();

            var aplicacion = new ApplicationBuilder(_proveedor);

            // El middleware se engancha igual que en la aplicación: después del
            // enrutador (aquí el endpoint se pone a mano en cada petición) y antes
            // de los endpoints.
            aplicacion.UseOutputCacheConfig();

            aplicacion.Run(contexto =>
            {
                Interlocked.Increment(ref _llegadas);
                alTerminal?.Invoke(contexto);
                return Task.CompletedTask;
            });

            _conducto = aplicacion.Build();
        }

        /// <summary>Peticiones que han llegado hasta el final del conducto.</summary>
        public int LlegadasAlTerminal => _llegadas;

        /// <summary>
        /// Ejecuta una petición contra el conducto con el endpoint del listado, que
        /// es el que llevaría el atributo OutputCache en la aplicación real.
        /// </summary>
        /// <param name="metodo">Método HTTP de la petición.</param>
        /// <param name="cookie">Cookie del navegador que hace la petición.</param>
        /// <param name="acceptLanguage">Cabecera Accept-Language del navegador.</param>
        /// <returns>Estado y cabecera Age de la respuesta.</returns>
        public async Task<Resultado> PeticionAsync(
            string metodo = "GET", string? cookie = null, string? acceptLanguage = null)
        {
            var contexto = new DefaultHttpContext { RequestServices = _proveedor };
            contexto.Request.Method = metodo;
            contexto.Request.Path = "/Productos";

            if (cookie is not null)
            {
                contexto.Request.Headers.Cookie = cookie;
            }

            if (acceptLanguage is not null)
            {
                contexto.Request.Headers.AcceptLanguage = acceptLanguage;
            }

            // El enrutador es quien deja el endpoint en la petición; aquí se pone a
            // mano para no montar el enrutador entero dentro de un test.
            contexto.SetEndpoint(new Endpoint(
                _ => Task.CompletedTask,
                new EndpointMetadataCollection(
                    new OutputCacheAttribute { PolicyName = "productos" }),
                displayName: null));

            await _conducto(contexto);

            return new Resultado(
                contexto.Response.StatusCode,
                contexto.Response.Headers.Age.ToString());
        }

        public void Dispose() => _proveedor.Dispose();
    }

    /// <summary>Lo que se observa de cada respuesta.</summary>
    /// <param name="Estado">Código HTTP de la respuesta.</param>
    /// <param name="Edad">Cabecera Age; vacía si la respuesta no vino de la caché.</param>
    private sealed record Resultado(int Estado, string Edad);
}
