namespace ProductosWeb.Shared.Enums;

/// <summary>
/// Estado de una puerta de login externo al recibirla en una petición.
/// Sirve para responder 404 con un motivo claro en lugar de un error de runtime.
/// </summary>
public enum PuertaEstado
{
    /// <summary>El proveedor no es uno de los cuatro que conoce la aplicación.</summary>
    NoExiste,

    /// <summary>Existe, pero Auth:{Proveedor}:Enabled no está en true.</summary>
    Cerrada,

    /// <summary>Activada en configuración, pero le faltan ClientId o ClientSecret.</summary>
    SinCredenciales,

    /// <summary>Registrada y lista para lanzar el reto OAuth 2.0.</summary>
    Abierta
}
