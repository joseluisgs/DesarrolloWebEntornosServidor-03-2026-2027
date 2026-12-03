using System.Globalization;
using Microsoft.AspNetCore.Localization;
using ProductosWeb.Shared.Infrastructures;

// ============================================================
// 06-Productos Identity - visión MVC (puerto 5089)
// .NET 10 · C# 14 · SQLite local · sin servicios externos
//
// El foco de este ejemplo es la identidad: quién entra y qué puede
// hacer. Identity con cookie por visión, registro y acceso en
// CuentaController, las cuatro puertas de login externo que se
// abren por configuración, passkeys desde MiCuenta y la política
// EsDueno que deja editar cada producto solo a su dueño. La capa
// de negocio vive en ProductosWeb.Shared y es la misma que usa la
// visión Razor Pages.
// ============================================================

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

// 1) MVC con anti-forgery y el formulario multipart de siempre.
builder.Services.AddMvcControllers();

// 2) Capa de negocio, base de datos, validación, sesión e identidad: todo del proyecto
//    compartido. Las cookies se nombran por visión (MVC) porque ignoran el puerto.
builder.Services
    .AddDatabase(builder.Configuration, builder.Environment)
    .AddServices()
    .AddValidation()
    .AddAntiForgery()
    .AddSessionState(".AspNetCore.Session.Mvc")
    .AddIdentityCookies("MVC")
    .AddExternalGates(builder.Configuration)
    .AddResourcePolicies();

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

// 5) La identidad va después del enrutador: la cookie de acceso monta el
//    ClaimsPrincipal de esta petición y la autorización decide con él si la
//    acción se sirve o se manda al visitante al acceso.
app.UseAuthentication();
app.UseAuthorization();

// 6) La sesión va a continuación: es la que entrega el carrito a cada petición.
//    TempData sigue sin necesitar registro alguno, porque su proveedor por
//    defecto ya trabaja con cookies.
app.UseSession();

// 7) En MVC las vistas leen TempData desde el layout y desde cada vista.
app.MapControllerRoute(
    name: "porDefecto",
    pattern: "{controller=Productos}/{action=Index}/{id?}");

app.Run();
