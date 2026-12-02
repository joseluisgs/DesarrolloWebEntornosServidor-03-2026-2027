using System.Globalization;
using Microsoft.AspNetCore.Localization;
using ProductosWeb.Shared.Infrastructures;

// ============================================================
// 05-Productos Estado - visión Razor Pages (puerto 5088)
// .NET 10 · C# 14 · SQLite local · sin servicios externos
//
// Mismo ejemplo que la visión MVC, pero con PageModels en lugar
// de controladores. El carrito en ISession, la cookie de
// preferencias, TempData y ViewData son los mismos del proyecto
// compartido: lo único que cambia es dónde se engancha la lógica
// de cada vista.
// ============================================================

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

// 1) Razor Pages con anti-forgery y el formulario multipart de siempre.
builder.Services.AddRazorPagesWeb();

// 2) Capa de negocio, base de datos, validación y sesión: todo del proyecto compartido.
builder.Services
    .AddDatabase(builder.Configuration, builder.Environment)
    .AddServices()
    .AddValidation()
    .AddAntiForgery()
    .AddSessionState(".AspNetCore.Session.RazorPages");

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
//    el carrito a cada página. TempData sigue sin necesitar registro alguno, porque
//    su proveedor por defecto ya trabaja con cookies.
app.UseSession();

// 6) En Razor Pages TempData funciona igual que en MVC.
app.MapRazorPages();

app.Run();
