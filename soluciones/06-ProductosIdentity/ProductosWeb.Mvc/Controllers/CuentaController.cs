using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProductosWeb.Shared.Infrastructures;
using ProductosWeb.Shared.Models;
using ProductosWeb.Shared.ViewModels;

namespace ProductosWeb.Mvc.Controllers;

/// <summary>
/// Controlador de cuentas: acceso, registro, salida, login externo y passkeys.
/// Es la visión MVC de las páginas del tema 19: la misma lógica que en Razor Pages,
/// repartida en acciones emparejadas (una GET que pinta y una POST que procesa).
/// Las rutas van escritas a mano con /Account/... porque son las que espera la cookie
/// de identidad: su LoginPath y su AccessDeniedPath apuntan exactamente ahí.
/// </summary>
/// <param name="signInManager">Gestor de accesos: claves, salida y passkeys.</param>
/// <param name="userManager">Gestor de usuarios: altas y passkeys guardadas.</param>
/// <param name="configuration">Configuración para saber qué puertas están abiertas.</param>
/// <param name="logger">Logger del controlador.</param>
public class CuentaController(
    SignInManager<AppUser> signInManager,
    UserManager<AppUser> userManager,
    IConfiguration configuration,
    ILogger<CuentaController> logger) : Controller
{
    /// <summary>
    /// Pinta el formulario de acceso.
    /// </summary>
    /// <param name="returnUrl">Página que quiso entrar el visitante sin identificarse.</param>
    /// <returns>Vista con el formulario.</returns>
    [HttpGet("/Account/Login")]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginInput { ReturnUrl = returnUrl });

    /// <summary>
    /// Recibe el formulario. PasswordSignInAsync comprueba el hash de la clave contra la
    /// base y, si coincide, escribe la cookie de identidad y devuelve un 302.
    /// </summary>
    /// <param name="input">Correo, clave y recordarme.</param>
    /// <returns>302 a la página que se pidió, o el mismo formulario con el error.</returns>
    [HttpPost("/Account/Login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var resultado = await signInManager.PasswordSignInAsync(
            input.Email, input.Password, input.RememberMe, lockoutOnFailure: false);

        if (resultado.Succeeded)
        {
            logger.LogInformation("Acceso correcto de {Email}", input.Email);
            return VuelveA(input.ReturnUrl);
        }

        // Un solo mensaje para correo y clave: decir cuál de los dos falló ayudaría a
        // un atacante a adivinar correos válidos.
        ModelState.AddModelError(string.Empty, resultado.IsLockedOut
            ? "La cuenta está bloqueada por demasiados intentos fallidos"
            : "El correo o la clave no son correctos");

        return View(input);
    }

    /// <summary>
    /// Pinta el formulario de alta de cuenta.
    /// </summary>
    /// <returns>Vista con el formulario.</returns>
    [HttpGet("/Account/Registro")]
    [AllowAnonymous]
    public IActionResult Registro() => View(new RegistroInput());

    /// <summary>
    /// Recibe el alta. CreateAsync aplica la política de claves y devuelve sus errores
    /// al mismo resumen de la vista; si todo va bien, SignInAsync deja al recién creado
    /// identificado en esta misma petición, sin obligarle a entrar después.
    /// </summary>
    /// <param name="input">Correo, clave y repetición de clave.</param>
    /// <returns>302 al catálogo, o el formulario con los motivos del rechazo.</returns>
    [HttpPost("/Account/Registro")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var usuario = new AppUser
        {
            UserName = input.Email,
            Email = input.Email,
            EmailConfirmed = true
        };

        var resultado = await userManager.CreateAsync(usuario, input.Password);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(input);
        }

        await signInManager.SignInAsync(usuario, isPersistent: false);
        TempData["Exito"] = $"Cuenta {input.Email} creada. Ya estás dentro";
        return RedirectToAction("Index", "Productos");
    }

    /// <summary>
    /// Cierra la sesión. SignOutAsync borra la cookie de identidad; la sesión de la
    /// aplicación (el carrito) es otra cosa, así que se vacía aparte: quien se va deja
    /// el carrito vacío para la siguiente visita del mismo navegador.
    /// </summary>
    /// <returns>302 al formulario de acceso.</returns>
    [HttpPost("/Account/Salir")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await signInManager.SignOutAsync();
        HttpContext.Session.Clear();
        logger.LogInformation("Sesión cerrada");
        return RedirectToAction(nameof(Login));
    }

    /// <summary>
    /// Aviso para quien llega identificado pero sin permiso: la política EsDueno ha
    /// devuelto un Forbid y el esquema de cookies ha aterrizado aquí.
    /// </summary>
    /// <returns>Vista con el aviso.</returns>
    [HttpGet("/Account/AccessDenied")]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    /// <summary>
    /// Zona personal: el correo con el que se entró y las passkeys guardadas en la
    /// cuenta. Desde aquí se crean y se eliminan; el botón de salida también vive aquí.
    /// </summary>
    /// <returns>Vista con la cuenta y sus passkeys.</returns>
    [HttpGet("/Account/MiCuenta")]
    [Authorize]
    public async Task<IActionResult> MiCuenta()
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var passkeys = await userManager.GetPasskeysAsync(usuario);
        return View(passkeys.ToList());
    }

    /// <summary>
    /// Lanza el reto OAuth 2.0 hacia el proveedor, o responde 404 si la puerta no está
    /// abierta. Con la puerta cerrada la app ni siquiera conoce el esquema: en lugar de
    /// una excepción en caliente, la vista PuertaCerrada explica el motivo con un 404.
    /// </summary>
    /// <param name="provider">Proveedor pedido en la URL.</param>
    /// <param name="returnUrl">Página a la que volver tras el proveedor.</param>
    /// <returns>302 al proveedor, o 404 con el motivo.</returns>
    [HttpGet("/Account/ExternalLogin")]
    [AllowAnonymous]
    public IActionResult ExternalLogin(string provider, string? returnUrl = null)
    {
        var motivo = OAuthConfig.MotivoPuerta(configuration, provider);

        if (motivo is not null)
        {
            logger.LogInformation("Puerta cerrada de {Provider}: {Motivo}", provider, motivo);
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("PuertaCerrada", new PuertaCerradaViewModel
            {
                Proveedor = provider,
                Motivo = motivo
            });
        }

        var esquema = OAuthConfig.Esquema(provider)!;
        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Cuenta", new { returnUrl });
        var properties = signInManager.ConfigureExternalAuthenticationProperties(esquema, redirectUrl);

        logger.LogInformation("Reto externo hacia {Provider}", esquema);
        return Challenge(properties, esquema);
    }

    /// <summary>
    /// Recibe el retorno del proveedor. Si esa cuenta externa ya estaba asociada
    /// (fila en AspNetUserLogins), el segundo acceso entra sin contraseña; si es la
    /// primera vez, se crea o se localiza la cuenta por correo, se asocia el acceso y
    /// se firma la cookie.
    /// </summary>
    /// <param name="returnUrl">Página que se pidió antes del reto.</param>
    /// <returns>302 al destino, o al acceso con el error en TempData.</returns>
    [HttpGet("/Account/ExternalLoginCallback")]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null)
    {
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            TempData["Error"] = "El proveedor no devolvió información de acceso";
            return RedirectToAction(nameof(Login));
        }

        // ¿Ya había una cuenta asociada a ese acceso? Entonces, dentro, sin contraseña.
        var existente = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
        if (existente is not null)
        {
            await signInManager.SignInAsync(existente, isPersistent: false);
            return VuelveA(returnUrl);
        }

        // Primera vez: la cuenta local nace con el correo que certifica el proveedor.
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "El proveedor no devolvió ningún correo";
            return RedirectToAction(nameof(Login));
        }

        var usuario = await userManager.FindByEmailAsync(email);
        if (usuario is null)
        {
            usuario = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
            var creacion = await userManager.CreateAsync(usuario);

            if (!creacion.Succeeded)
            {
                TempData["Error"] = "No se pudo crear la cuenta con el correo del proveedor";
                return RedirectToAction(nameof(Login));
            }
        }

        var vinculo = await userManager.AddLoginAsync(usuario, info);
        if (!vinculo.Succeeded)
        {
            TempData["Error"] = "No se pudo asociar el acceso externo a la cuenta";
            return RedirectToAction(nameof(Login));
        }

        await signInManager.SignInAsync(usuario, isPersistent: false);
        logger.LogInformation("Acceso externo asociado de {Provider} para {Email}", info.LoginProvider, email);
        return VuelveA(returnUrl);
    }

    /// <summary>
    /// Primer paso de crear una passkey: devuelve las opciones de creación en JSON y
    /// guarda el estado del reto en una cookie que solo puede leer el servidor.
    /// </summary>
    /// <returns>JSON con las opciones WebAuthn para navigator.credentials.create().</returns>
    [HttpPost("/Account/PasskeyCreationOptions")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyCreationOptions()
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return NotFound();
        }

        var nombre = usuario.UserName ?? usuario.Email ?? "usuario";

        var opciones = await signInManager.MakePasskeyCreationOptionsAsync(new PasskeyUserEntity
        {
            Id = await userManager.GetUserIdAsync(usuario),
            Name = nombre,
            DisplayName = nombre
        });

        return Content(opciones, "application/json");
    }

    /// <summary>
    /// Segundo paso: recibe la credencial que ha creado el dispositivo, verifica la
    /// atestación y la guarda en AspNetUserPasskeys con AddOrUpdatePasskeyAsync.
    /// </summary>
    /// <param name="credential">Credencial devuelta por el navegador, en JSON.</param>
    /// <returns>JSON con ok y, si falla, el motivo.</returns>
    [HttpPost("/Account/PasskeyAttestation")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyAttestation(string credential)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return NotFound();
        }

        var resultado = await signInManager.PerformPasskeyAttestationAsync(credential);
        if (!resultado.Succeeded)
        {
            return JsonError(StatusCodes.Status400BadRequest,
                resultado.Failure?.Message ?? "No se pudo verificar la passkey");
        }

        // El estado del reto nombra a una cuenta; se comprueba que es la conectada.
        var usuarioId = await userManager.GetUserIdAsync(usuario);
        if (!string.Equals(resultado.UserEntity?.Id, usuarioId, StringComparison.Ordinal))
        {
            return JsonError(StatusCodes.Status400BadRequest,
                "La passkey no pertenece a la cuenta que está conectada");
        }

        var guardado = await userManager.AddOrUpdatePasskeyAsync(usuario, resultado.Passkey);
        if (!guardado.Succeeded)
        {
            return JsonError(StatusCodes.Status400BadRequest, "No se pudo guardar la passkey");
        }

        logger.LogInformation("Passkey creada para {Email}", usuario.Email);
        return Json(new { ok = true });
    }

    /// <summary>
    /// Elimina una passkey de la cuenta conectada. El id llega en base64url, que es la
    /// forma en que WebAuthn lo maneja en el navegador; la base de datos lo guarda como
    /// bytes y para eso está esta conversión.
    /// </summary>
    /// <param name="id">Identificador de la credencial en base64url.</param>
    /// <returns>302 a MiCuenta con el aviso.</returns>
    [HttpPost("/Account/PasskeyEliminar")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyEliminar(string id)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return RedirectToAction(nameof(Login));
        }

        try
        {
            var credencial = DeBase64Url(id);
            var resultado = await userManager.RemovePasskeyAsync(usuario, credencial);
            TempData[resultado.Succeeded ? "Exito" : "Error"] = resultado.Succeeded
                ? "Passkey eliminada"
                : "No se pudo eliminar la passkey";
        }
        catch (FormatException)
        {
            TempData["Error"] = "El identificador de la passkey no es válido";
        }

        return RedirectToAction(nameof(MiCuenta));
    }

    /// <summary>
    /// Primer paso de entrar con passkey: devuelve las opciones de solicitud en JSON.
    /// Si el visitante ha escrito su correo, solo se piden las passkeys de esa cuenta;
    /// sin correo, el navegador puede ofrecerlas todas (interfaz condicional).
    /// </summary>
    /// <param name="email">Correo escrito en el formulario, si lo hay.</param>
    /// <returns>JSON con las opciones WebAuthn para navigator.credentials.get().</returns>
    [HttpPost("/Account/PasskeyRequestOptions")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyRequestOptions(string? email)
    {
        AppUser? usuario = null;

        if (!string.IsNullOrWhiteSpace(email))
        {
            usuario = await userManager.FindByEmailAsync(email) ?? await userManager.FindByNameAsync(email);
        }

        var opciones = await signInManager.MakePasskeyRequestOptionsAsync(usuario);
        return Content(opciones, "application/json");
    }

    /// <summary>
    /// Segundo paso del acceso con passkey: PasskeySignInAsync verifica la firma con la
    /// clave pública guardada y, si es válida, escribe la cookie de identidad como
    /// haría PasswordSignInAsync.
    /// </summary>
    /// <param name="credential">Afirmación devuelta por el navegador, en JSON.</param>
    /// <param name="returnUrl">Página a la que volver tras entrar.</param>
    /// <returns>JSON con ok y el destino, o el motivo del rechazo.</returns>
    [HttpPost("/Account/PasskeyAssertion")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyAssertion(string credential, string? returnUrl = null)
    {
        var resultado = await signInManager.PasskeySignInAsync(credential);

        if (resultado.Succeeded)
        {
            logger.LogInformation("Acceso con passkey correcto");
            return Json(new { ok = true, destino = Destino(returnUrl) });
        }

        return JsonError(StatusCodes.Status401Unauthorized,
            "La passkey no es válida o ha caducado el reto; vuelve a intentarlo");
    }

    /// <summary>
    /// Solo admite destinos locales: ReturnUrl viene de la query y una URL externa
    /// mandaría al visitante recién identificado a otra web.
    /// </summary>
    /// <param name="returnUrl">Destino pedido.</param>
    /// <returns>Redirect al destino si es local; al catálogo en caso contrario.</returns>
    private IActionResult VuelveA(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Productos")!;

    /// <summary>Versión de <see cref="VuelveA"/> para el destino que devuelve el JSON.</summary>
    private string Destino(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/")!;

    /// <summary>Respuesta de error en JSON con el código de estado correspondiente.</summary>
    private JsonResult JsonError(int estado, string mensaje) =>
        new JsonResult(new { ok = false, mensaje }) { StatusCode = estado };

    /// <summary>De base64url (WebAuthn) a los bytes que guarda Identity.</summary>
    private static byte[] DeBase64Url(string id)
    {
        var base64 = id.Replace('-', '+').Replace('_', '/');
        base64 = base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '=');
        return Convert.FromBase64String(base64);
    }
}
