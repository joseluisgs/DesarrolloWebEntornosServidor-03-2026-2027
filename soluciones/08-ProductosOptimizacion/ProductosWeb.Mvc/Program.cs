using System.Globalization;
using Microsoft.AspNetCore.Localization;
using ProductosWeb.Shared.Infrastructures;
using ProductosWeb.Shared.Middleware;
using Serilog;

// ============================================================
// 08-Productos Optimización - visión MVC (puerto 5093)
// .NET 10 · C# 14 · SQLite local · sin servicios externos
//
// El foco de este ejemplo es el rendimiento del punto 21: la caché
// en memoria con GetOrCreateAsync, la caché de salida con política
// por etiqueta e invalidación tras cada escritura, la compresión
// Brotli/gzip de las respuestas y el health check de comprobación.
// La capa de negocio vive en ProductosWeb.Shared y es la misma que
// usa la visión Razor Pages.
// ============================================================

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Serilog se configura ANTES del builder: si el arranque falla
// antes de que exista el contenedor de servicios, el error
// también queda escrito.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/productos-mvc-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Sustituye el logger por defecto por Serilog: los ILogger<T> de
    // controladores y servicios no se entera del cambio.
    builder.Host.UseSerilog();

    // 1) MVC con anti-forgery y el formulario multipart de siempre.
    builder.Services.AddMvcControllers();

    // 2) Opciones tipadas: sección App y sección Storage ligadas a sus
    //    clases, con validación al arrancar (ValidateOnStart).
    builder.Services.AddAppOptions(builder.Configuration);

    // 3) Los tres concerns de rendimiento del punto 21: caché en memoria,
    //    compresión Brotli/gzip y caché de salida con su política por etiqueta.
    builder.Services
        .AddCaching()
        .AddResponseCompressionConfig()
        .AddOutputCacheConfig();

    // 4) Health check: un endpoint que contesta 200 mientras la aplicación esté viva.
    builder.Services.AddHealthChecks();

    // 5) Capa de negocio, base de datos, validación y sesión: todo del proyecto compartido.
    builder.Services
        .AddDatabase(builder.Configuration, builder.Environment)
        .AddServices()
        .AddValidation()
        .AddAntiForgery()
        .AddSessionState(".AspNetCore.Session.Mvc")
        .AddGlobalExceptionHandler();

    // 6) Cultura por defecto: español de España, para que los decimales se pinten con coma.
    var culturas = new[] { new CultureInfo("es-ES") };
    builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        options.DefaultRequestCulture = new RequestCulture(culturas[0]);
        options.SupportedCultures = culturas;
        options.SupportedUICultures = culturas;
    });

    var app = builder.Build();

    // 1) La base de datos se crea y se siembra aquí, no en un migrador aparte.
    await app.InitializeDatabaseAsync(app.Environment.IsDevelopment());

    // 2) Compresión: lo más arriba de todo el conducto, para que comprima también
    //    lo que sirven la caché de salida y la página de desarrollador.
    app.UseResponseCompressionConfig();

    // 3) El manejador global va el primero de los que interceptan la petición y ANTES
    //    de UseRouting, para interceptar todo lo que salga de los endpoints. En
    //    producción no hay nadie más y es él quien traduce cada excepción a su código
    //    HTTP; en desarrollo está por fuera y la página de desarrollador, que está más
    //    adentro, se adelanta a pintar la traza completa antes de que el manejador
    //    llegue a ver el fallo.
    app.UseMiddleware<GlobalExceptionHandler>();

    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseHsts();
    }

    app.UseRequestLocalization();
    app.UseStaticFiles();
    app.UseRouting();

    // 4) Caché de salida DESPUÉS del enrutador: solo así sabe a qué endpoint apunta
    //    cada petición antes de decidir si la guarda o la sirve. Va fuera de la sesión
    //    a propósito: si la sesión estuviera por dentro, su cookie se escribiría cuando
    //    la respuesta ya hubiera pasado por aquí y la política no podría detectarla.
    app.UseOutputCacheConfig();

    // 5) La sesión va después de la caché de salida y antes de los endpoints: es la que
    //    entrega el carrito a cada petición. TempData sigue sin necesitar registro
    //    alguno, porque su proveedor por defecto ya trabaja con cookies.
    app.UseSession();

    // 6) En MVC las vistas leen TempData desde el layout y desde cada vista.
    app.MapControllerRoute(
        name: "porDefecto",
        pattern: "{controller=Productos}/{action=Index}/{id?}");

    // 7) Health check: un endpoint que contesta 200 mientras la aplicación esté viva.
    app.MapHealthChecks("/health");

    app.Run();
}
catch (Exception ex)
{
    // Sin el catch, un arranque fallido pasaría en silencio por el log:
    // aquí queda escrito el motivo real antes de que el proceso termine.
    Log.Fatal(ex, "La aplicación no ha podido arrancar");
    throw;
}
finally
{
    // Obligatorio: sin esto los últimos mensajes se quedan en el buffer
    // y no llegan ni a consola ni al fichero.
    Log.CloseAndFlush();
}
