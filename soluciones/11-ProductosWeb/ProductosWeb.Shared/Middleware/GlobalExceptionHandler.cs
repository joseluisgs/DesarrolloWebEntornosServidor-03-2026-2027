using Microsoft.AspNetCore.Http;

namespace ProductosWeb.Shared.Middleware;

/// <summary>
/// Manejador global de excepciones: intercepta cualquier excepción que escape de un
/// endpoint, le asigna un <c>ErrorId</c>, la registra en el log y la traduce a un código
/// HTTP con un mensaje coherente, sin repetir <c>try/catch</c> en cada acción.
/// La página genérica se sirve reejecutando <c>/Config/Error</c> con el mismo contexto:
/// así el código de estado no se pierde (un 500 sigue siendo 500 en la respuesta) y la
/// vista puede pintar el ErrorId que acaba de guardarse.
/// </summary>
/// <param name="registro">Logger de la categoría del middleware: el ErrorId queda escrito aquí.</param>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> registro) : IMiddleware
{
    /// <summary>
    /// Intenta pasar la petición y, si algo revienta, monta la respuesta de error: JSON
    /// para quien la pide con <c>Accept: application/json</c>, página genérica para el
    /// navegador. En Development no llega a actuar: la página de desarrollador está más
    /// adentro en el conducto y se adelanta a pintar la traza.
    /// </summary>
    /// <param name="context">Contexto HTTP de la petición en curso.</param>
    /// <param name="siguiente">Resto del conducto, del que forman parte los endpoints.</param>
    /// <returns>Tarea asíncrona de la petición.</returns>
    public async Task InvokeAsync(HttpContext context, RequestDelegate siguiente)
    {
        try
        {
            await siguiente(context);
        }
        catch (Exception excepcion)
        {
            // Si la respuesta ya ha empezado a salir no queda margen para rehacerla:
            // se relanza la excepción y el cliente ve cómo se corta la conexión.
            if (context.Response.HasStarted)
            {
                throw;
            }

            // Ocho caracteres bastan para que el usuario los lea por teléfono.
            var errorId = Guid.NewGuid().ToString()[..8];
            var (codigo, mensaje) = Mapear(excepcion);

            registro.LogError(
                excepcion,
                "Excepción no manejada. ErrorId: {ErrorId}, respuesta HTTP {Codigo}",
                errorId,
                codigo);

            context.Response.StatusCode = codigo;
            context.Items["ErrorId"] = errorId;

            if (EsPeticionJson(context))
            {
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    errorId,
                    message = mensaje,
                    timestamp = DateTime.UtcNow
                });
                return;
            }

            // Reejecuta la ruta de error con el mismo contexto: la vista pinta el aviso
            // genérico y la referencia del incidente, y el código de estado se conserva.
            // El endpoint se limpia antes: el enrutador se salta el matching si ya hay
            // uno fijado, y sin este paso volvería a ejecutar la acción que acaba de
            // reventar en lugar de la página de error.
            context.Request.Path = "/Config/Error";
            context.SetEndpoint(null);
            await siguiente(context);
        }
    }

    /// <summary>
    /// Traduce cada excepción a su código HTTP. Aquí solo conviven las excepciones del
    /// framework: las de dominio (no encontrado, regla de negocio, no autorizado) entran
    /// en el ejemplo 11, donde este mismo mapa se queda corto y crece.
    /// </summary>
    private static (int Codigo, string Mensaje) Mapear(Exception excepcion) => excepcion switch
    {
        KeyNotFoundException noEncontrado => (StatusCodes.Status404NotFound, noEncontrado.Message),
        BadHttpRequestException malaPeticion => (StatusCodes.Status400BadRequest, malaPeticion.Message),
        _ => (StatusCodes.Status500InternalServerError, "Ha ocurrido un error interno")
    };

    /// <summary>Quien pide JSON recibe JSON; el navegador pide HTML y se lleva la página.</summary>
    private static bool EsPeticionJson(HttpContext context) =>
        context.Request.Headers.Accept.ToString()
            .Contains("application/json", StringComparison.OrdinalIgnoreCase);
}
