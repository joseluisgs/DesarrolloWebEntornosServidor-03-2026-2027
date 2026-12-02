using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;

namespace ProductosWeb.Test.TestDoubles;

/// <summary>
/// Sesión en memoria para los tests: guarda los pares clave-valor tal como haría la
/// de verdad, sin middleware ni navegador. Así se prueba el carrito como si hubiera
/// una petición real detrás, y varias instancias del servicio pueden compartir la
/// misma sesión para simular varias peticiones del mismo visitante.
/// </summary>
public class FakeSession : ISession
{
    private readonly Dictionary<string, byte[]> _datos = new();

    /// <inheritdoc />
    public string Id { get; } = "sesion-de-prueba";

    /// <inheritdoc />
    public bool IsAvailable => true;

    /// <inheritdoc />
    public IEnumerable<string> Keys => _datos.Keys;

    /// <inheritdoc />
    public void Clear() => _datos.Clear();

    /// <inheritdoc />
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc />
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc />
    public void Remove(string key) => _datos.Remove(key);

    /// <inheritdoc />
    public void Set(string key, byte[] value) => _datos[key] = value;

    /// <inheritdoc />
    public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) =>
        _datos.TryGetValue(key, out value);
}
