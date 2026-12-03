namespace ProductosWeb.Shared.ViewModels;

/// <summary>
/// Motivo por el que una puerta de login externo ha respondido 404.
/// La vista PuertaCerrada pinta este modelo: el proveedor que se pidió y la razón
/// concreta, para que el 404 explique algo en lugar de devolver una página en blanco.
/// </summary>
public class PuertaCerradaViewModel
{
    /// <summary>Proveedor que se pidió en la URL, tal y como llegó.</summary>
    public string Proveedor { get; init; } = string.Empty;

    /// <summary>Motivo legible: no existe, está cerrada o le faltan credenciales.</summary>
    public string Motivo { get; init; } = string.Empty;
}
