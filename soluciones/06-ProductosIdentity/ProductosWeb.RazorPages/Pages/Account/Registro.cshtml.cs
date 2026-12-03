using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Models;
using ProductosWeb.Shared.ViewModels;

namespace ProductosWeb.RazorPages.Pages.Account;

/// <summary>
/// Página de alta de cuenta de la visión Razor Pages, equivalente a la acción
/// Registro del CuentaController de la visión MVC. Su ruta es /Account/Registro.
/// El [AllowAnonymous] va en la página entera: en Razor Pages la autorización
/// se aplica a la página, no a un handler suelto.
/// </summary>
/// <param name="userManager">Gestor de usuarios: aplica la política de claves al guardar.</param>
/// <param name="signInManager">Gestor de accesos: deja identificado al recién creado.</param>
[AllowAnonymous]
public class RegistroModel(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager) : PageModel
{
    /// <summary>Formulario que se pinta en la vista.</summary>
    [BindProperty]
    public RegistroInput Input { get; set; } = new();

    /// <summary>
    /// Pinta el formulario de alta.
    /// </summary>
    /// <returns>La propia página.</returns>
    public void OnGet() { }

    /// <summary>
    /// Recibe el alta. CreateAsync aplica la política de claves y devuelve sus errores
    /// al mismo resumen de la vista; si todo va bien, SignInAsync deja al recién creado
    /// identificado en esta misma petición, sin obligarle a entrar después.
    /// </summary>
    /// <returns>302 al catálogo, o la misma página con los motivos del rechazo.</returns>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var usuario = new AppUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            EmailConfirmed = true
        };

        var resultado = await userManager.CreateAsync(usuario, Input.Password);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        await signInManager.SignInAsync(usuario, isPersistent: false);
        TempData["Exito"] = $"Cuenta {Input.Email} creada. Ya estás dentro";
        return RedirectToPage("/Productos/Index");
    }
}
