using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using ProductosWeb.Shared.Middleware;

namespace ProductosWeb.Test.Middleware;

/// <summary>
/// Tests del manejador global de excepciones: traduce cada tipo de fallo a su código
/// HTTP, entrega siempre un ErrorId, reejecuta la página genérica conservando el
/// código de estado y contesta en JSON a quien lo pide como una API. Es la pieza que
/// en producción se pone en lugar de la página de desarrollador.
/// </summary>
[TestFixture]
public class GlobalExceptionHandlerTests
{
    /// <summary>
    /// Monta el contexto de una petición y deja el cuerpo de la respuesta en un
    /// MemoryStream, para poder leer lo que el manejador escribe.
    /// </summary>
    /// <returns>Contexto HTTP listo para usar.</returns>
    private static DefaultHttpContext Contexto()
    {
        var contexto = new DefaultHttpContext();
        contexto.Request.Path = "/Productos";
        contexto.Response.Body = new MemoryStream();

        // Los servicios del contexto hacen falta para que WriteAsJsonAsync
        // encuentre sus opciones de serialización.
        var servicios = new ServiceCollection();
        servicios.AddOptions();
        contexto.RequestServices = servicios.BuildServiceProvider();

        return contexto;
    }

    /// <summary>Lee el cuerpo de la respuesta como texto.</summary>
    /// <param name="contexto">Contexto cuya respuesta se lee.</param>
    /// <returns>Contenido escrito en la respuesta.</returns>
    private static string Leer(HttpContext contexto)
    {
        var memoria = (MemoryStream)contexto.Response.Body;
        memoria.Position = 0;
        using var lector = new StreamReader(
            memoria, Encoding.UTF8, detectEncodingFromByteOrderMarks: false,
            bufferSize: 1024, leaveOpen: true);
        return lector.ReadToEnd();
    }

    [TestFixture]
    public class TraduccionDeExcepciones
    {
        [Test]
        public async Task ExcepcionGenerica_Produccion_Responde500YReejecutaLaPaginaDeError()
        {
            // Arrange
            var manejador = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
            var contexto = Contexto();
            var llamadas = 0;
            RequestDelegate siguiente = ctx =>
            {
                llamadas++;
                if (llamadas == 1)
                {
                    throw new NullReferenceException("Excepción deliberada");
                }

                return ctx.Response.WriteAsync("pagina-de-error");
            };

            // Act
            await manejador.InvokeAsync(contexto, siguiente);

            // Assert
            contexto.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
            llamadas.Should().Be(2);
            contexto.Request.Path.Value.Should().Be("/Config/Error");
            contexto.Items["ErrorId"].Should().BeOfType<string>().Which.Should().HaveLength(8);
            Leer(contexto).Should().Contain("pagina-de-error");
        }

        [Test]
        public async Task KeyNotFound_Produccion_Responde404YReejecutaLaPaginaDeError()
        {
            // Arrange: falla la primera vez y, como en el caso genérico, la segunda
            // llamada es la reejecución de la ruta de error
            var manejador = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
            var contexto = Contexto();
            var llamadas = 0;
            RequestDelegate siguiente = _ =>
            {
                llamadas++;
                if (llamadas == 1)
                {
                    throw new KeyNotFoundException("El producto 99 no existe");
                }

                return Task.CompletedTask;
            };

            // Act
            await manejador.InvokeAsync(contexto, siguiente);

            // Assert
            contexto.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
            llamadas.Should().Be(2);
            contexto.Request.Path.Value.Should().Be("/Config/Error");
            contexto.Items.Should().ContainKey("ErrorId");
        }

        [Test]
        public async Task PeticionJson_Produccion_DevuelveJsonConElErrorId()
        {
            // Arrange: una API que pide JSON con la cabecera Accept
            var manejador = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
            var contexto = Contexto();
            contexto.Request.Headers.Accept = "application/json";
            RequestDelegate siguiente = _ => throw new InvalidOperationException("Fallo interno");

            // Act
            await manejador.InvokeAsync(contexto, siguiente);

            // Assert
            contexto.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
            contexto.Response.ContentType.Should().StartWith("application/json");
            Leer(contexto).Should().Contain("errorId")
                .And.Contain("Ha ocurrido un error interno")
                .And.Contain("timestamp");
        }
    }

    [TestFixture]
    public class Limites
    {
        [Test]
        public async Task RespuestaYaIniciada_RelanzaLaExcepcion()
        {
            // Arrange: la respuesta ya ha empezado a salir, no hay margen para rehacerla
            var manejador = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
            var contexto = Contexto();
            contexto.Features.Set<IHttpResponseFeature>(new RespuestaIniciada());
            RequestDelegate siguiente = _ => throw new InvalidOperationException("Tarde demais");

            // Act
            var accion = () => manejador.InvokeAsync(contexto, siguiente);

            // Assert
            await accion.Should().ThrowAsync<InvalidOperationException>();
        }

        [Test]
        public async Task SinFallo_NoTocaLaRespuesta()
        {
            // Arrange
            var manejador = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
            var contexto = Contexto();
            RequestDelegate siguiente = ctx => ctx.Response.WriteAsync("todo bien");

            // Act
            await manejador.InvokeAsync(contexto, siguiente);

            // Assert
            contexto.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
            contexto.Items.Should().NotContainKey("ErrorId");
            Leer(contexto).Should().Contain("todo bien");
        }
    }

    /// <summary>Característica mínima que dice que la respuesta ya ha empezado.</summary>
    private sealed class RespuestaIniciada : IHttpResponseFeature
    {
        /// <inheritdoc />
        public int StatusCode { get; set; } = StatusCodes.Status200OK;

        /// <inheritdoc />
        public string? ReasonPhrase { get; set; }

        /// <inheritdoc />
        public bool HasStarted { get; set; } = true;

        /// <inheritdoc />
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

        /// <inheritdoc />
        public Stream Body { get; set; } = Stream.Null;

        /// <inheritdoc />
        public void OnStarting(Func<object, Task> callback, object state)
        {
        }

        /// <inheritdoc />
        public void OnCompleted(Func<object, Task> callback, object state)
        {
        }
    }
}
