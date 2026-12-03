# 06 - Productos Identity

El mismo catálogo de los cinco ejemplos anteriores, ahora con usuarios detrás: quién entra, por qué puerta y qué puede hacer cada uno una vez dentro. **Identity con cookies**, alta y acceso con contraseña, las cuatro puertas de login externo que se abren por configuración, passkeys guardadas en la cuenta y una política de recurso que deja editar cada producto solo a su dueño. Todo en **las dos visiones** (Razor Pages y MVC) sobre la misma capa de negocio compartida.

## Descripción

Los ejemplos anteriores no preguntaban nunca quién era el visitante: cualquiera que llegara podía editar y borrar cualquier producto. El tema 19 monta encima la identidad, y con ella llegan tres preguntas nuevas. Quién eres, que resuelve la cookie de Identity. Por dónde entras, que resuelven la contraseña, el proveedor externo o la passkey. Y qué te dejo hacer, que resuelven los atributos y las políticas de autorización.

| Pieza | Dónde vive |
|-------|-----------|
| Usuario de Identity | `ProductosWeb.Shared/Models/AppUser.cs` |
| Contexto con las tablas de Identity | `Shared/Data/ProductsDbContext.cs` (`IdentityDbContext<AppUser>`) |
| Cookies de identidad y política de claves | `Shared/Infrastructures/AuthenticationConfig.cs` |
| Puertas de login externo | `Shared/Infrastructures/OAuthConfig.cs` |
| Política EsDueno | `Shared/Infrastructures/AuthorizationConfig.cs` y `Shared/Authorization/` |
| Semilla de usuarios | `Shared/Data/Seed/UserSeeder.cs` |
| Visión Razor Pages (puerto 5090) | `ProductosWeb.RazorPages/Pages/Account/` |
| Visión MVC (puerto 5089) | `ProductosWeb.Mvc/Controllers/CuentaController.cs` y `Views/Cuenta/` |
| Tests | `ProductosWeb.Test/` (controlador de cuentas, manejador de la política y mapeo del dueño) |

## Las vistas del ejemplo

| Vista | MVC | Razor Pages | Qué demuestra |
|-------|-----|-------------|---------------|
| Acceso | `GET/POST /Account/Login` | `GET/POST /Account/Login` | contraseña, un solo mensaje de error y las cuatro puertas |
| Registro | `GET/POST /Account/Registro` | `GET/POST /Account/Registro` | la política de claves de Identity rechazando una clave floja |
| Salida | `POST /Account/Salir` | `POST /Account/Salir` | borra la cookie de identidad y vacía el carrito |
| Zona personal | `GET /Account/MiCuenta` | `GET /Account/MiCuenta` | el correo conectado y las passkeys guardadas |
| Puerta externa | `GET /Account/ExternalLogin?provider=...` | igual | reto OAuth 2.0, o 404 explicando por qué no |
| Retorno del proveedor | `GET /Account/ExternalLoginCallback` | igual | asocia el acceso a la cuenta y firma la cookie |
| Acceso denegado | `GET /Account/AccessDenied` | igual | aquí aterriza el `Forbid()` de la política |
| Catálogo, carrito y descarga | sin identificar | sin identificar | se mira sin entrar: nadie necesita cuenta para ver |
| Alta, edición y subir | `[Authorize]` | `[Authorize]` en la página | hay que estar dentro para escribir |
| Borrar | política EsDueno | política EsDueno | solo el dueño de ese producto |

La diferencia entre las dos últimas filas es el corazón del ejemplo: `[Authorize]` contesta si el visitante está identificado, y la política EsDueno contesta además si ese identificado es el dueño del producto concreto que quiere tocar.

## Quién entra: Identity con cookies

`AddIdentityCookies` registra Identity sobre el contexto del catálogo y configura su cookie. Recibe el nombre de la visión como parámetro, porque las cookies ignoran el puerto: con la misma cookie, `localhost:5089` y `localhost:5090` se pisarían la identidad al alternar entre una visión y otra.

```csharp
services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = $".AspNetCore.Identity.Application.{vista}";
    options.Cookie.HttpOnly = true;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    options.SlidingExpiration = true;
});
```

`LoginPath` es la respuesta a un `Challenge` y `AccessDeniedPath` es la respuesta a un `Forbid`: sin esas dos líneas, entrar sin identificarse o no tener permiso acabaría en una página genérica que no explica nada. La cookie temporal del login externo se nombra igual por visión, porque es la que guarda los claims del proveedor entre la ida y la vuelta de OAuth 2.0.

La política de claves es del ejemplo, y se cambia en una sola línea: ocho caracteres como mínimo, con mayúscula, dígito y símbolo, más un correo único. `Clave1234!`, la clave de los usuarios sembrados, la cumple.

**Ejemplo real:** Gmail te deja entrar con la contraseña o con un código del teléfono, y Netflix recuerda en qué cuenta estás mientras navegas. Aquí la cuenta vive en `AspNetUsers`, la contraseña se guarda hasheada por Identity y la sesión es la cookie de arriba.

## Las cuatro puertas de login externo

La aplicación conoce cuatro proveedores, y cada uno solo se registra si está activado y tiene credenciales completas. Con la puerta cerrada el esquema ni siquiera existe, así que la app no puede lanzar el reto: en lugar de una excepción en caliente, la propia vista responde un 404 con el motivo.

| Puerta | Esquema OAuth | Credenciales |
|--------|---------------|--------------|
| Google | `Google` | `Google:ClientId` y `Google:ClientSecret` |
| Microsoft | `MicrosoftAccount` | `Microsoft:ClientId` y `Microsoft:ClientSecret` |
| GitHub | `GitHub` | `GitHub:ClientId` y `GitHub:ClientSecret` |
| Twitter | `Twitter` | `Twitter:ClientId` y `Twitter:ClientSecret` |

Los `Enabled` están a `false` en `appsettings.json` de las dos visiones, que es el estado en el que se reparte el ejemplo. Para abrir una puerta hacen falta dos cosas: poner su `Enabled` a `true` y dar de alta sus credenciales, que nunca van en el repositorio.

```bash
cd ProductosWeb.Mvc
dotnet user-secrets set "Auth:Google:Enabled" "true"
dotnet user-secrets set "Google:ClientId" "tu-client-id.apps.googleusercontent.com"
dotnet user-secrets set "Google:ClientSecret" "tu-client-secret"
```

El motivo de cada rechazo sale de un único sitio, para que las dos visiones expliquen exactamente lo mismo:

```csharp
public static string? MotivoPuerta(IConfiguration configuration, string proveedor) =>
    Estado(configuration, proveedor) switch
    {
        PuertaEstado.NoExiste => $"No existe la puerta \"{proveedor}\"...",
        PuertaEstado.Cerrada => $"La puerta de {proveedor} está cerrada...",
        PuertaEstado.SinCredenciales => $"La puerta de {proveedor} está activada, pero le faltan credenciales...",
        _ => null
    };
```

El flujo completo es el de siempre en OAuth 2.0: `/Account/ExternalLogin` devuelve un `Challenge` con el `state` y el `nonce` montados, el navegador se va al proveedor, y `/Account/ExternalLoginCallback` recibe el retorno. Si esa cuenta externa ya estaba asociada en `AspNetUserLogins`, el segundo acceso entra sin contraseña. Si es la primera vez, se crea o se localiza la cuenta por el correo que certifica el proveedor, se asocia el acceso y se firma la cookie.

## Las passkeys

Una passkey es un par de claves que vive en el dispositivo: aquí solo se guarda la pública, y entrar con ella es un gesto (huella, cara o PIN) en lugar de escribir la clave. El ejemplo monta los dos flujos que enseña el tema, ambos en JSON y ambos llamados desde el mismo `wwwroot/js/passkeys.js`.

| Flujo | Dónde | Pasos |
|-------|-------|-------|
| Entrar con passkey | `/Account/Login` | `PasskeyRequestOptions` devuelve las opciones, `PasskeyAssertion` verifica la firma |
| Crear passkey | `/Account/MiCuenta` | `PasskeyCreationOptions` devuelve las opciones, `PasskeyAttestation` verifica y guarda |

Cada paso es un POST con token anti-forgery, igual que cualquier otro formulario del ejemplo: el script monta un `URLSearchParams`, añade el token que ya estaba en la página y manda la credencial como un campo más. En Razor Pages las URLs llevan el parámetro de handler (`?handler=PasskeyAssertion`), que es como Razor Pages nombra a los métodos del PageModel.

Hacen falta dos detalles de Identity para que funcione. El primero, el esquema de tablas: sin `options.Stores.SchemaVersion = IdentitySchemaVersions.Version3` no existe la tabla `AspNetUserPasskeys` y guardar una passkey falla al escribir. El segundo, comprobar que la credencial es del usuario conectado: el estado del reto nombra a una cuenta, y ese nombre se compara con el de la cookie antes de guardar nada.

La passkey no sustituye a la contraseña, la complementa: en la vista de acceso conviven las dos, y en la zona personal se crean y se eliminan.

## Quién puede hacer qué: la política EsDueno

`[Authorize]` solo puede contestar una cosa: si hay un usuario identificado. Para preguntar si ese usuario es el dueño del producto que quiere tocar hace falta una política de recurso, que evalúa un requisito contra un objeto concreto. Es el 19.3.5, y son tres piezas.

```csharp
// El requisito: no lleva estado, así que basta una instancia.
public sealed class EsDuenoRequirement : IAuthorizationRequirement
{
    public static EsDuenoRequirement Instancia { get; } = new();
}

// El manejador: recibe los claims de la petición y el recurso, y decide.
public sealed class EsDuenoHandler : AuthorizationHandler<EsDuenoRequirement, ProductDto>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, EsDuenoRequirement requirement, ProductDto producto)
    {
        var usuarioId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is not null && string.Equals(usuarioId, producto.OwnerId, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
```

La política se registra con su nombre y se pide desde el servidor sobre el producto real, nunca sobre un dato que venga del formulario:

```csharp
var decision = await autorizacion.AuthorizeAsync(User, producto, AuthorizationConfig.PoliticaEsDueno);
if (!decision.Succeeded)
{
    return Forbid();
}
```

| Acción | Protección |
|--------|-----------|
| `Crear`, `Editar`, `Subir` (GET y POST) | `[Authorize]`: basta con estar identificado |
| `Editar` (GET y POST) y `Eliminar` | `[Authorize]` más la política EsDueno sobre ese producto |
| `Index`, `Vista`, `Descargar`, `Carrito` | ninguna: el catálogo es público |

El dueño se rellena en el alta con la claim `ClaimTypes.NameIdentifier` de la cookie, y `ProductService.UpdateAsync` copia campo a campo sin tocar `OwnerId`, así que un producto no cambia de dueño porque alguien lo edite. Las vistas pintan los enlaces de editar y borrar solo en los productos de quien mira, pero eso es comodidad y no seguridad: quien escriba la URL a mano se encuentra el `Forbid()` del PageModel o del controlador.

> **Nota:** en Razor Pages el `[Authorize]` va en la clase del PageModel, no en un handler suelto: el compilador lo rechaza con el aviso `MVC1001`. Por eso la página del catálogo, que mezcla un listado abierto con un borrado protegido, comprueba a mano `User.Identity?.IsAuthenticated` y devuelve un `Challenge()` antes de evaluar la política.

## Cómo ejecutarlo

```bash
dotnet restore
dotnet build
dotnet run --project ProductosWeb.RazorPages   # http://localhost:5090
dotnet run --project ProductosWeb.Mvc          # http://localhost:5089
```

Para recorrerlo a mano no hace nada que recordar: la página de acceso trae las dos cuentas escritas en una nota debajo del formulario. Entra con `ana@prueba.com` y `Clave1234!` y verás que los productos 1, 2 y 3 tienen enlace de editar y los otros dos no; si cambias el 4 por el 1 en la URL de edición, acabas en la página de acceso denegado. Con `luis@prueba.com` (misma clave) pasa lo contrario.

La base de datos es un `productos.db` local por visión: en Development se borra y se siembra con cada arranque, así que siempre partes de los mismos dos usuarios y los mismos 5 productos. Quien quiera probar una puerta externa necesita credenciales propias de ese proveedor; sin ellas, el ejemplo se queda en el 404 explicativo, que es justo lo que interesa ver.

## Tests

```bash
dotnet test
```

Ciento doce pruebas: veinte de este ejemplo y las noventa y dos de los ejemplos anteriores, que siguen en verde. Las nuevas cubren el controlador de cuentas (acceso correcto y incorrecto, registro rechazado y aceptado, salida que vacía la sesión, puerta cerrada con su motivo y zona personal sin usuario), el manejador de la política EsDueno con sus cinco casos (dueño, ajeno, sin claim, producto sin dueño y recurso de otro tipo), el alta que rellena el dueño y las dos acciones que devuelven `Forbid()` sin tocar la base, y el mapeo que arrastra `OwnerId` hasta el DTO.

## Verificación de las dos visiones

Las dos visiones se comprueban con la misma lista de aserciones, y el bloque de identidad va antes de todo lo demás porque a partir de ahí las peticiones viajan autenticadas. El visitante anónimo ve el catálogo y el pie, pero `/Productos/Crear` y `/Account/MiCuenta` le devuelven un 302 al acceso. Las cuatro puertas responden 404 con el motivo y la página de acceso las pinta las cuatro marcadas como cerradas. Un POST sin token corta con 400, una clave mala devuelve el formulario con un único mensaje y la correcta cierra con 302 y el correo en el menú. La zona personal muestra el correo y el hueco de la passkey, y el servidor devuelve las opciones WebAuthn con su `challenge`. Ana ve sus tres productos y no los de Luis, y editar el cuarto acaba en `AccessDenied`. Después sigue pasando todo lo del ejemplo 05 (multipart, rechazos, descargas, cookie de preferencia, carrito y altas), se borra un producto propio con su aviso, se registra un usuario nuevo con una clave floja rechazada primero, y la salida vacía el carrito y devuelve el menú al estado anónimo.

El estado tras la última revisión: build **0/0**, **112/112** tests, **290/290** comprobaciones de humo (145 por visión) y **0** caracteres no latinos en 123 ficheros.

## Errores frecuentes al tocarlo

| Error | Causa |
|-------|-------|
| `MVC1001: 'AllowAnonymousAttribute' cannot be applied to Razor Page handler methods` | En Razor Pages la autorización se aplica a la página, no a un handler suelto: el atributo va en la clase del PageModel |
| Guardar una passkey falla al escribir | Falta `options.Stores.SchemaVersion = IdentitySchemaVersions.Version3`, sin la cual no existe la tabla `AspNetUserPasskeys` |
| Un proveedor externo revienta en caliente en lugar de responder 404 | El esquema no está registrado: comprueba el `Enabled` y que las credenciales estén completas en user-secrets |
| `CS8602` o un `NullReferenceException` al leer la claim del dueño | `FindFirstValue` devuelve null si no hay claim: el manejador lo comprueba antes de comparar |
| Al editar, el producto cambia de dueño | `UpdateAsync` no debe tocar `OwnerId`: se copia campo a campo salvo ese |
| El test se confunde con dos `SignInResult` | `Microsoft.AspNetCore.Mvc` también define uno: usa el alias `IdentitySignInResult` para el de Identity |
| Las dos visiones se pisan la identidad | Las cookies ignoran el puerto: cada visión necesita su propio nombre de cookie |
| PowerShell 5.1 maltrata los acentos de un script | Lee los `.ps1` como ANSI salvo que lleven BOM UTF-8 |

## Qué mirar después

- **07-ProductosConfiguracion** — el tema 20: los tres `appsettings`, opciones tipadas, user-secrets y Serilog.
