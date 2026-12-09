using Microsoft.AspNetCore.Mvc;
using ProductosWeb.Shared.Binders;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración compartida de MVC y Razor Pages.
/// Las dos visiones del ejemplo usan los mismos avisos de anti-forgery: el comportamiento
/// del formulario es idéntico en ambas.
/// </summary>
public static class MvcConfig
{
    /// <summary>
    /// Configura los controladores MVC con el anti-forgery por defecto y la localización
    /// del tema 22: AddViewLocalization da el localizador de vistas y
    /// AddDataAnnotationsLocalization el de los mensajes de validación.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddMvcControllers(this IServiceCollection services)
    {
        services.AddControllersWithViews()
            .AddViewLocalization()
            .AddDataAnnotationsLocalization();

        services.Configure<MvcOptions>(RegistraEnlazadorDecimal);
        return services;
    }

    /// <summary>
    /// Configura Razor Pages con el mismo anti-forgery y las mismas piezas de
    /// localización que la visión MVC: el comportamiento es idéntico en ambas.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddRazorPagesWeb(this IServiceCollection services)
    {
        services.AddRazorPages()
            .AddViewLocalization()
            .AddDataAnnotationsLocalization();

        services.Configure<MvcOptions>(RegistraEnlazadorDecimal);
        return services;
    }

    /// <summary>
    /// El enlazador decimal propio va el primero de la lista: así el precio del
    /// formulario se lee con CultureInfo.InvariantCulture en las dos visiones, y
    /// "3,50" y "3.50" valen lo mismo en cualquier equipo. Los controladores y las
    /// páginas leen los mismos MvcOptions, así que un único registro vale para ambas.
    /// </summary>
    /// <param name="opciones">Opciones de MVC compartidas por controladores y páginas.</param>
    private static void RegistraEnlazadorDecimal(MvcOptions opciones) =>
        opciones.ModelBinderProviders.Insert(0, new DecimalModelBinderProvider());

    /// <summary>
    /// Ajustes comunes del anti-forgery: la vista emite el token con el form Tag Helper
    /// y los POST lo exigen con ValidateAntiForgeryToken.
    /// No se toca HeaderName: ese ajuste es para llamadas AJAX que mandan el token en una
    /// cabecera; los formularios de este ejemplo usan el campo oculto de siempre.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddAntiForgery(this IServiceCollection services)
    {
        services.AddAntiforgery();
        return services;
    }
}
