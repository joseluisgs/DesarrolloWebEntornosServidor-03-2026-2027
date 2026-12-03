using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using ProductosWeb.Mvc.Controllers;
using ProductosWeb.Shared.Models;
using ProductosWeb.Shared.ViewModels;
using ProductosWeb.Test.TestDoubles;

// Microsoft.AspNetCore.Mvc también trae un SignInResult: para no confundirnos,
// el de Identity se nombra siempre con este alias.
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace ProductosWeb.Test.Controllers;

/// <summary>
/// Tests del controlador de cuentas: acceso, registro, salida y las puertas de login
/// externo. Los gestores de Identity se simulan: lo que se comprueba aquí es cómo
/// reacciona el controlador a lo que devuelven (cookie escrita, errores al resumen,
/// 404 con el motivo de la puerta), no cómo funcionan por dentro.
/// </summary>
[TestFixture]
public class CuentaControllerTests
{
    private Mock<UserManager<AppUser>> _usuarios = null!;
    private Mock<SignInManager<AppUser>> _accesos = null!;
    private CuentaController _controlador = null!;
    private FakeSession _sesion = null!;

    [SetUp]
    public void SetUp()
    {
        // UserManager y SignInManager se construyen con mocks de sus constructores:
        // el almacén de usuarios hace de contenedor y el resto va a null, que es la
        // receta habitual para simularlos sin levantar Identity entero.
        _usuarios = new Mock<UserManager<AppUser>>(
            Mock.Of<IUserStore<AppUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);

        _accesos = new Mock<SignInManager<AppUser>>(
            _usuarios.Object,
            new HttpContextAccessor(),
            Mock.Of<IUserClaimsPrincipalFactory<AppUser>>(),
            Options.Create(new IdentityOptions()),
            NullLogger<SignInManager<AppUser>>.Instance,
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<AppUser>>());

        // Configuración de fábrica: las cuatro puertas cerradas.
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:Google:Enabled"] = "false",
                ["Auth:Microsoft:Enabled"] = "false",
                ["Auth:GitHub:Enabled"] = "false",
                ["Auth:Twitter:Enabled"] = "false"
            })
            .Build();

        _sesion = new FakeSession();
        var http = new DefaultHttpContext { Session = _sesion };

        _controlador = new CuentaController(
            _accesos.Object, _usuarios.Object, configuracion, NullLogger<CuentaController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };

        // TempData necesita un proveedor; con uno simulado basta para leer y escribir.
        _controlador.TempData = new TempDataDictionary(
            new DefaultHttpContext(), new Mock<ITempDataProvider>().Object);

        // El controlador usa Url.IsLocalUrl para decidir adónde manda tras entrar.
        var url = new Mock<IUrlHelper>();
        url.Setup(u => u.IsLocalUrl(It.IsAny<string?>()))
            .Returns<string?>(destino => destino is not null
                && destino.StartsWith('/')
                && !destino.StartsWith("//")
                && !destino.StartsWith("/\\"));
        _controlador.Url = url.Object;
    }

    [TearDown]
    public void TearDown() => _controlador?.Dispose();

    // --- Acceso -----------------------------------------------------------------

    [Test]
    public async Task Login_CredencialesCorrectas_RedirigeAlDestinoLocal()
    {
        // Arrange
        _accesos
            .Setup(g => g.PasswordSignInAsync("ana@prueba.com", "Clave1234!", false, false))
            .ReturnsAsync(IdentitySignInResult.Success);

        var formulario = new LoginInput
        {
            Email = "ana@prueba.com",
            Password = "Clave1234!",
            ReturnUrl = "/Productos/Editar/3"
        };

        // Act
        var resultado = await _controlador.Login(formulario);

        // Assert: 302 al destino que se pidió, sin pasar por la vista.
        var redirect = resultado.Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be("/Productos/Editar/3");
    }

    [Test]
    public async Task Login_CredencialesCorrectas_SinDestinoVaAlCatalogo()
    {
        // Arrange
        _accesos
            .Setup(g => g.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), false))
            .ReturnsAsync(IdentitySignInResult.Success);

        // Act
        var resultado = await _controlador.Login(new LoginInput
        {
            Email = "ana@prueba.com",
            Password = "Clave1234!"
        });

        // Assert: sin ReturnUrl se va al catálogo, que es la página por defecto.
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(nameof(ProductosController.Index));
    }

    [Test]
    public async Task Login_CredencialesIncorrectas_DevuelveLaVistaConUnSoloMensaje()
    {
        // Arrange
        _accesos
            .Setup(g => g.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), false))
            .ReturnsAsync(IdentitySignInResult.Failed);

        var formulario = new LoginInput { Email = "ana@prueba.com", Password = "mal" };

        // Act
        var resultado = await _controlador.Login(formulario);

        // Assert: un único mensaje para correo y clave, para no delatar correos válidos.
        resultado.Should().BeOfType<ViewResult>();
        _controlador.ModelState[string.Empty]!.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Be("El correo o la clave no son correctos");
    }

    [Test]
    public async Task Login_FormularioVacio_NoLlamaAlGestorDeAccesos()
    {
        // Arrange: sin correo, DataAnnotations ya han marcado el modelo como inválido.
        var formulario = new LoginInput { Email = "", Password = "" };
        _controlador.ModelState.AddModelError(nameof(LoginInput.Email), "El correo es obligatorio");

        // Act
        var resultado = await _controlador.Login(formulario);

        // Assert
        resultado.Should().BeOfType<ViewResult>();
        _accesos.Verify(
            g => g.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<bool>()),
            Times.Never);
    }

    // --- Registro ----------------------------------------------------------------

    [Test]
    public async Task Registro_CreacionRechazada_VuelcaLosErroresEnElModelo()
    {
        // Arrange: la política de claves de Identity rechaza la clave.
        _usuarios
            .Setup(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordTooShort",
                Description = "Passwords must be at least 8 characters."
            }));

        var formulario = new RegistroInput
        {
            Email = "nuevo@prueba.com",
            Password = "123",
            ConfirmPassword = "123"
        };

        // Act
        var resultado = await _controlador.Registro(formulario);

        // Assert: se vuelve al formulario y el motivo llega al resumen.
        resultado.Should().BeOfType<ViewResult>();
        _controlador.ModelState[string.Empty]!.Errors
            .Should().Contain(e => e.ErrorMessage.Contains("at least 8 characters"));
    }

    [Test]
    public async Task Registro_Correcto_DejaAlUsuarioIdentificadoYSigueAlCatalogo()
    {
        // Arrange
        _usuarios
            .Setup(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);

        AppUser? creado = null;
        _accesos
            .Setup(g => g.SignInAsync(It.IsAny<AppUser>(), false, null))
            .Callback<AppUser, bool, string?>((usuario, _, _) => creado = usuario)
            .Returns(Task.CompletedTask);

        var formulario = new RegistroInput
        {
            Email = "nuevo@prueba.com",
            Password = "Clave1234!",
            ConfirmPassword = "Clave1234!"
        };

        // Act
        var resultado = await _controlador.Registro(formulario);

        // Assert: la cuenta nace con el correo como nombre de usuario.
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(nameof(ProductosController.Index));
        creado.Should().NotBeNull();
        creado!.UserName.Should().Be("nuevo@prueba.com");
        creado.EmailConfirmed.Should().BeTrue();
        _controlador.TempData["Exito"].Should().BeOfType<string>()
            .Which.Should().Contain("creada");
    }

    // --- Salida -------------------------------------------------------------------

    [Test]
    public async Task Salir_BorraLaCookieYVaciaLaSesion()
    {
        // Arrange: en la sesión hay un carrito que no debe sobrevivir a la salida.
        _sesion.Set("carrito", System.Text.Encoding.UTF8.GetBytes("1,2,3"));
        var cerrada = false;
        _accesos.Setup(g => g.SignOutAsync()).Callback(() => cerrada = true);

        // Act
        var resultado = await _controlador.Salir();

        // Assert
        cerrada.Should().BeTrue();
        _sesion.Keys.Should().BeEmpty();
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(nameof(CuentaController.Login));
    }

    // --- Puertas de login externo ---------------------------------------------------

    [Test]
    public void ExternalLogin_PuertaCerrada_Devuelve404ConElMotivo()
    {
        // Arrange: Auth:Google:Enabled está a false en la configuración de arriba.

        // Act
        var resultado = _controlador.ExternalLogin("Google", "/Productos/Index");

        // Assert: 404 y la vista que explica el motivo, no una excepción en caliente.
        _controlador.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);

        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        vista.ViewName.Should().Be("PuertaCerrada");

        var modelo = vista.Model.Should().BeOfType<PuertaCerradaViewModel>().Subject;
        modelo.Proveedor.Should().Be("Google");
        modelo.Motivo.Should().Contain("cerrada");
    }

    [Test]
    public void ExternalLogin_ProveedorDesconocido_Devuelve404ConElListadoDePuertas()
    {
        // Act
        var resultado = _controlador.ExternalLogin("Facebook");

        // Assert
        _controlador.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);

        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<PuertaCerradaViewModel>().Subject;
        modelo.Motivo.Should().Contain("Google, Microsoft, GitHub y Twitter");
    }

    // --- Zona personal ---------------------------------------------------------------

    [Test]
    public async Task MiCuenta_SinUsuarioConectado_VuelveAlAcceso()
    {
        // Arrange: la cookie ya no vale y UserManager no devuelve a nadie.
        _usuarios.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync((AppUser?)null);

        // Act
        var resultado = await _controlador.MiCuenta();

        // Assert
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(nameof(CuentaController.Login));
    }
}
