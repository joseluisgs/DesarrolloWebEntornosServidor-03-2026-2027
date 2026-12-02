using System.Globalization;
using Microsoft.AspNetCore.Localization;
using ProductosWeb.Shared.Infrastructures;

// ============================================================
// 05-Productos Estado - visión MVC (puerto 5087)
// .NET 10 · C# 14 · SQLite local · sin servicios externos
//
// El foco de este ejemplo es el estado entre peticiones: el
// carrito guardado en ISession, la cookie de preferencias con
// sus marcas (HttpOnly, SameSite), TempData para los avisos de
// una sola lectura y ViewData para pasar datos de la petición
// a la vista. La capa de negocio vive en ProductosWeb.Shared y
// es la misma que usa la visión Razor Pages.
// ============================================================

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

// 1) MVC con anti-forgery y el formulario multipart de siempre.
builder.Services.AddMvcControllers();

// 2) Capa de negocio, base de datos, validación y sesión: todo del proyecto compartido.
builder.Services
    .AddDatabase(builder.Configuration, builder.Environment)
    .AddServices()
    .AddValidation()
    .AddAntiForgery()
    .AddSessionState(".AspNetCore.Session.Mvc");

// 3) Cultura por defecto: español de España, para que los decimales se pinten con coma.
var culturas = new[] { new CultureInfo("es-ES") };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(culturas[0]);
    options.SupportedCultures = culturas;
    options.SupportedUICultures = culturas;
});

var app = builder.Build();

// 4) La base de datos se crea y se siembra aquí, no en un migrador aparte.
await app.InitializeDatabaseAsync(app.Environment.IsDevelopment());

app.UseRequestLocalization();
app.UseStaticFiles();
app.UseRouting();

// 5) La sesión va después del enrutador y antes de los endpoints: es la que entrega
//    el carrito a cada petición. TempData sigue sin necesitar registro alguno, porque
//    su proveedor por defecto ya trabaja con cookies.
app.UseSession();

// 6) En MVC las vistas leen TempData desde el layout y desde cada vista.
app.MapControllerRoute(
    name: "porDefecto",
    pattern: "{controller=Productos}/{action=Index}/{id?}");

app.Run();
