using Microsoft.EntityFrameworkCore;
using ProductosWeb.Shared.Data;
using ProductosWeb.Shared.Data.Seed;

namespace ProductosWeb.Shared.Infrastructures;

/// <summary>
/// Configuración de la base de datos.
/// El DbContext y el seeder se registran aquí, no en Program.cs.
/// El proveedor lo decide la configuración: SQLite para trabajar en local
/// sin instalar nada, PostgreSQL cuando la aplicación corre dentro de un
/// contenedor (ejemplo 11), que es donde vive el compose.
/// </summary>
public static class DatabaseConfig
{
    /// <summary>
    /// Registra el proveedor de base de datos elegido en configuración y el seeder del catálogo.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="configuration">Configuración de la app (appsettings + user-secrets + variables de entorno).</param>
    /// <param name="environment">Entorno actual; en producción no se admite la cadena por defecto.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    /// <exception cref="InvalidOperationException">
    /// Si falta la cadena de conexión obligatoria para el proveedor elegido.
    /// </exception>
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var proveedor = configuration["Database:Provider"] ?? "Sqlite";
        var esPostgres = proveedor.Equals("Postgres", StringComparison.OrdinalIgnoreCase);
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (esPostgres)
        {
            // En Postgres no hay cadena por defecto razonable: sin ella la app
            // arrancaría contra un sitio que no existe y fallaría en mitad del camino.
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Falta la cadena de conexión de PostgreSQL (ConnectionStrings:DefaultConnection).");
            }
        }
        else
        {
            connectionString ??= "Data Source=productos.db";

            // En producción la cadena por defecto sería un fichero compartido entre instancias:
            // mejor que la app pare a que arranque con una base de datos que no es la suya.
            if (!environment.IsDevelopment() && connectionString == "Data Source=productos.db")
            {
                throw new InvalidOperationException(
                    "Falta la cadena de conexión. Configúrala con 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"'.");
            }
        }

        services.AddDbContext<ProductsDbContext>(options =>
        {
            if (esPostgres)
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseSqlite(connectionString);
            }
        });

        // El seeder es un servicio más: lo resuelve la extensión de inicialización.
        services.AddScoped<ProductSeeder>();

        return services;
    }
}
