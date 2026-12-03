using System.ComponentModel.DataAnnotations;

namespace ProductosWeb.Shared.ViewModels;

/// <summary>
/// Formulario de acceso con correo y clave.
/// El tema 19 lo llama LoginInput: son los dos campos que van al
/// SignInManager.PasswordSignInAsync, más el ReturnUrl que deja el Challenge
/// para devolver al visitante a la página que pidió sin estar identificado.
/// </summary>
public class LoginInput
{
    /// <summary>Correo con el que se entra (obligatorio y con formato de correo).</summary>
    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Clave de la cuenta, pintada con puntos en el navegador.</summary>
    [Required(ErrorMessage = "La clave es obligatoria")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Si la cookie de identidad debe durar más allá de cerrar el navegador.</summary>
    [Display(Name = "Recordarme")]
    public bool RememberMe { get; set; }

    /// <summary>Página a la que volver tras entrar; si no es local, se ignora.</summary>
    public string? ReturnUrl { get; set; }
}
