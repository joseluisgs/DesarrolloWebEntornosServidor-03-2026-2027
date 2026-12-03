using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using NUnit.Framework;
using ProductosWeb.Shared.Authorization;
using ProductosWeb.Shared.Dtos;
using ProductosWeb.Shared.Models.Enums;

namespace ProductosWeb.Test.Authorization;

/// <summary>
/// Tests del manejador de la política EsDueno.
/// Es la pieza que decide si el usuario de la petición es el dueño del producto que
/// quiere tocar: se le pasa el recurso (un ProductDto) y los claims de la cookie, y
/// devuelve una decisión. Aquí se prueba sola, con un AuthorizationHandlerContext
/// montado a mano, que es para lo que sirve.
/// </summary>
[TestFixture]
public class EsDuenoHandlerTests
{
    private readonly EsDuenoHandler _manejador = new();

    /// <summary>
    /// Monta el contexto de autorización como lo haría el middleware: los requisitos de
    /// la política, el usuario de la petición y el recurso sobre el que se decide.
    /// </summary>
    /// <param name="usuarioId">Valor de la claim ClaimTypes.NameIdentifier; null sin claim.</param>
    /// <param name="duenoId">OwnerId del producto.</param>
    /// <returns>Contexto listo para pasarle al manejador.</returns>
    private static AuthorizationHandlerContext Contexto(string? usuarioId, string? duenoId)
    {
        var identidades = new List<ClaimsIdentity>();

        if (usuarioId is not null)
        {
            identidades.Add(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, usuarioId)], "pruebas"));
        }

        var producto = new ProductDto(1, "Auriculares Sonora Air", "Cancelación de ruido.",
            89.90m, 10, 2024, ProductCategory.Audio, false, "/images/producto-sin-imagen.svg", true)
        {
            OwnerId = duenoId
        };

        return new AuthorizationHandlerContext(
            [EsDuenoRequirement.Instancia],
            new ClaimsPrincipal(identidades),
            producto);
    }

    [Test]
    public async Task Handle_UsuarioEsElDueno_CumpleElRequisito()
    {
        // Arrange
        var contexto = Contexto(usuarioId: "u-ana-42", duenoId: "u-ana-42");

        // Act
        await _manejador.HandleAsync(contexto);

        // Assert
        contexto.HasSucceeded.Should().BeTrue();
        contexto.HasFailed.Should().BeFalse();
    }

    [Test]
    public async Task Handle_UsuarioDistintoDelDueno_NoCumpleNada()
    {
        // Arrange: luis intenta editar un producto de ana.
        var contexto = Contexto(usuarioId: "u-luis-77", duenoId: "u-ana-42");

        // Act
        await _manejador.HandleAsync(contexto);

        // Assert: no se cumple y no se falla tampoco: la política simplemente no pasa.
        contexto.HasSucceeded.Should().BeFalse();
        contexto.HasFailed.Should().BeFalse();
    }

    [Test]
    public async Task Handle_SinClaimDeIdentificacion_NoCumpleNada()
    {
        // Arrange: un usuario sin la claim que identifica al dueño.
        var contexto = Contexto(usuarioId: null, duenoId: "u-ana-42");

        // Act
        await _manejador.HandleAsync(contexto);

        // Assert
        contexto.HasSucceeded.Should().BeFalse();
    }

    [Test]
    public async Task Handle_ProductoSinDueno_NoCumpleNada()
    {
        // Arrange: producto antiguo sin OwnerId; nadie debe poder editarlo.
        var contexto = Contexto(usuarioId: "u-ana-42", duenoId: null);

        // Act
        await _manejador.HandleAsync(contexto);

        // Assert
        contexto.HasSucceeded.Should().BeFalse();
    }

    [Test]
    public async Task Handle_RecursoQueNoEsUnProducto_NoLanzaYNiega()
    {
        // Arrange: un recurso de otro tipo (por ejemplo, una cadena) no debe provocar
        // una excepción en caliente: mejor negar que adivinar.
        var contexto = new AuthorizationHandlerContext(
            [EsDuenoRequirement.Instancia],
            new ClaimsPrincipal(new ClaimsIdentity()),
            "no soy un producto");

        // Act
        var accion = () => _manejador.HandleAsync(contexto);

        // Assert
        await accion.Should().NotThrowAsync();
        contexto.HasSucceeded.Should().BeFalse();
    }
}
