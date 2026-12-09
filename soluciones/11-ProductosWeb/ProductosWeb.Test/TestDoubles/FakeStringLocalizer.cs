using Microsoft.Extensions.Localization;

namespace ProductosWeb.Test.TestDoubles;

/// <summary>
/// Localizador de cadena para los tests, sin ensamblado ni ficheros .resx detrás.
/// Se comporta como el localizador REAL cuando una clave no tiene traducción: devuelve
/// la propia clave. Eso basta para que los controladores y los PageModels del ejemplo 11
/// puedan construirse en los tests, y hace que un mensaje en español literal (la clave
/// es ya la frase) salga idéntico, que es justo lo que comprueban las aserciones.
/// Para probar de verdad los .resx está SharedResourceTests, que usa el localizador de
/// la casa contra el ensamblado de cada visión.
/// </summary>
/// <typeparam name="T">Clase marcadora del recurso (SharedResource de cada visión).</typeparam>
/// <param name="traducciones">
/// Traducciones opcionales: si una clave está aquí, se devuelve el valor en su lugar.
/// </param>
public class FakeStringLocalizer<T>(
    IReadOnlyDictionary<string, string>? traducciones = null) : IStringLocalizer<T>
    where T : class
{
    /// <inheritdoc />
    public LocalizedString this[string name]
    {
        get
        {
            if (traducciones is not null && traducciones.TryGetValue(name, out var traducido))
            {
                return new LocalizedString(name, traducido, resourceNotFound: false);
            }

            // Sin traducción: se devuelve la propia clave, como hace el localizador real.
            return new LocalizedString(name, name, resourceNotFound: true);
        }
    }

    /// <inheritdoc />
    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            var baseString = this[name];
            return new LocalizedString(
                name,
                string.Format(baseString.Value, arguments),
                resourceNotFound: baseString.ResourceNotFound);
        }
    }

    /// <inheritdoc />
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        => traducciones?.Select(par => new LocalizedString(par.Key, par.Value)) ?? [];
}
