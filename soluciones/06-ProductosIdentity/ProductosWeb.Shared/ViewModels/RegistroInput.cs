using System.ComponentModel.DataAnnotations;

namespace ProductosWeb.Shared.ViewModels;

/// <summary>
/// Formulario de alta de cuenta.
/// Los DataAnnotations cubren lo evidente (campos obligatorios y formato); la política
/// de claves de Identity (8 caracteres, mayúscula, dígito y símbolo) la comprueba el
/// UserManager al guardar y sus errores llegan al mismo resumen de la vista.
/// </summary>
public class RegistroInput
{
    /// <summary>Correo de la cuenta (obligatorio, con formato y único en la base).</summary>
    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Clave de la cuenta: mínimo 8 caracteres según la política del ejemplo.</summary>
    [Required(ErrorMessage = "La clave es obligatoria")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La clave debe tener al menos 8 caracteres")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Repetición de la clave: la comparación la hace Compare con el campo Password.</summary>
    [Required(ErrorMessage = "Repite la clave")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las claves no coinciden")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
