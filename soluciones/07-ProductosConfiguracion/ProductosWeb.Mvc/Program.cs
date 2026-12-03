using System.Globalization;
using Microsoft.AspNetCore.Localization;
using ProductosWeb.Shared.Infrastructures;
using ProductosWeb.Shared.Middleware;
using Serilog;

// ============================================================
// 07-Productos Configuración - visión MVC (puerto 5091)
// .NET 10 · C# 14 · SQLite local · sin servicios externos
//
// El foco de este ejemplo es la configuración del punto 20 y el
// registro del punto 23: la sección App ligada a una clase
// tipada que se inyecta, ValidateOnStart que corta el arranque
// si falta la clave obligatoria, los secretos de desarrollo, el
// conducto de errores según el entorno con su manejador global
// y Serilog como logger estructurado. La capa de negocio vive
// en ProductosWeb.Shared y es la misma que usa la visión
// Razor Pages.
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

    // 3) Capa de negocio, base de datos, validación y sesión: todo del proyecto compartido.
    builder.Services
        .AddDatabase(builder.Configuration, builder.Environment)
        .AddServices()
        .AddValidation()
        .AddAntiForgery()
        .AddSessionState(".AspNetCore.Session.Mvc")
        .AddGlobalExceptionHandler();

    // 4) Cultura por defecto: español de España, para que los decimales se pinten con coma.
    var culturas = new[] { new CultureInfo("es-ES") };
    builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        options.DefaultRequestCulture = new RequestCulture(culturas[0]);
        options.SupportedCultures = culturas;
        options.SupportedUICultures = culturas;
    });

    var app = builder.Build();

    // 5) La base de datos se crea y se siembra aquí, no en un migrador aparte.
    await app.InitializeDatabaseAsync(app.Environment.IsDevelopment());

    // 6) El manejador global va el primero y ANTES de UseRouting, para interceptar
    //    todo lo que salga de los endpoints. En producción no hay nadie más y es él
    //    quien traduce cada excepción a su código HTTP; en desarrollo está por fuera
    //    y la página de desarrollador, que está más adentro, se adelanta a pintar la
    //    traza completa antes de que el manejador llegue a ver el fallo.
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

    // 7) La sesión va después del enrutador y antes de los endpoints: es la que entrega
    //    el carrito a cada petición. TempData sigue sin necesitar registro alguno, porque
    //    su proveedor por defecto ya trabaja con cookies.
    app.UseSession();

    // 8) En MVC las vistas leen TempData desde el layout y desde cada vista.
    app.MapControllerRoute(
        name: "porDefecto",
        pattern: "{controller=Productos}/{action=Index}/{id?}");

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
