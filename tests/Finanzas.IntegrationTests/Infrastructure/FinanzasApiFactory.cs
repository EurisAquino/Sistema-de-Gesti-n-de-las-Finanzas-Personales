using Finanzas.Modules.Identidad.Features.Auth;
using Finanzas.Modules.Identidad.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;

[assembly: AssemblyFixture(typeof(FinanzasApiFactory))]

namespace Finanzas.IntegrationTests.Infrastructure;

/// <summary>
/// Levanta la API completa contra una base de datos MySQL temporal (una por ejecución) que se elimina al finalizar.
/// La cadena del servidor se lee de testsettings.json o de la variable FINANZAS_TESTS_ConnectionStrings__MySqlServer.
/// Si MySQL no está disponible, las pruebas se omiten en lugar de fallar.
/// </summary>
public class FinanzasApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly Uri BaseHttps = new("https://localhost");

    private readonly string _servidor;
    private readonly string _baseDatos = $"finanzas_test_{Guid.NewGuid():N}";
    private string? _motivoNoDisponible;

    public FinanzasApiFactory()
    {
        var configuracion = new ConfigurationBuilder()
            .AddJsonFile("testsettings.json", optional: true)
            .AddEnvironmentVariables("FINANZAS_TESTS_")
            .Build();

        _servidor = configuracion.GetConnectionString("MySqlServer")
            ?? throw new InvalidOperationException("Configure ConnectionStrings:MySqlServer para las pruebas de integración.");
    }

    /// <summary>Credenciales del administrador inicial, generadas al azar en cada ejecución (nunca fijas en el código).</summary>
    public string AdminUserName { get; } = $"admin{Guid.NewGuid():N}"[..20];

    public string AdminPassword { get; } = Cuentas.NuevaPassword();

    /// <summary>Todo lo que la API escribe en los logs durante las pruebas.</summary>
    public LogCapture Logs { get; } = new();

    private bool BaseDatosDisponible => _motivoNoDisponible is null;

    public async ValueTask InitializeAsync()
    {
        try
        {
            await using var conexion = new MySqlConnection(_servidor);
            await conexion.OpenAsync();
        }
        catch (Exception ex) when (ex is MySqlException or InvalidOperationException)
        {
            _motivoNoDisponible = ex.Message;
            return;
        }

        // Arranca el host: aplica las migraciones de todos los módulos y crea roles y administrador inicial.
        _ = Server;
    }

    /// <summary>Cliente anónimo que conserva cookies y adjunta el token anti-CSRF como lo hace el frontend.</summary>
    public HttpClient CrearCliente()
    {
        Assert.SkipUnless(BaseDatosDisponible, $"MySQL no disponible para pruebas de integración: {_motivoNoDisponible}");
        return CreateDefaultClient(BaseHttps, new CsrfTokenHandler(), new CookieContainerHandler());
    }

    /// <summary>Cliente que no envía el token anti-CSRF, para verificar la protección.</summary>
    public HttpClient CrearClienteSinCsrf()
    {
        Assert.SkipUnless(BaseDatosDisponible, $"MySQL no disponible para pruebas de integración: {_motivoNoDisponible}");
        return CreateDefaultClient(BaseHttps, new CookieContainerHandler());
    }

    public Task<HttpClient> CrearClienteAdminAsync() => CrearClienteAutenticadoAsync(AdminUserName, AdminPassword);

    public async Task<HttpClient> CrearClienteAutenticadoAsync(string login, string password)
    {
        var client = CrearCliente();
        var response = await client.PostJsonAsync("/api/auth/login", new LoginRequest(login, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return client;
    }

    /// <summary>Acceso directo a la base del módulo de identidad para verificar auditoría y datos persistidos.</summary>
    internal async Task<T> ConsultarIdentidadAsync<T>(Func<IdentidadDbContext, Task<T>> consulta)
    {
        await using var scope = Services.CreateAsyncScope();
        return await consulta(scope.ServiceProvider.GetRequiredService<IdentidadDbContext>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var cadena = new MySqlConnectionStringBuilder(_servidor) { Database = _baseDatos }.ConnectionString;

        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Finanzas", cadena);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("ADMIN_EMAIL", $"{AdminUserName}@example.com");
        builder.UseSetting("ADMIN_USERNAME", AdminUserName);
        builder.UseSetting("ADMIN_PASSWORD", AdminPassword);
        // Revalida el security stamp en cada solicitud para comprobar la revocación inmediata de sesiones.
        builder.UseSetting("Auth:SecurityStampValidationInterval", "00:00:00");
        // Todas las pruebas comparten la misma IP; el límite de intentos de login no debe interferir.
        builder.UseSetting("Auth:LoginPermitLimit", "100000");
        builder.ConfigureLogging(logging => logging.AddProvider(Logs));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        if (BaseDatosDisponible)
        {
            await using var conexion = new MySqlConnection(_servidor);
            await conexion.OpenAsync();
            await using var comando = new MySqlCommand($"DROP DATABASE IF EXISTS `{_baseDatos}`", conexion);
            await comando.ExecuteNonQueryAsync();
        }

        GC.SuppressFinalize(this);
    }
}

/// <summary>API con base de datos propia, para pruebas que necesitan un único administrador en el sistema.</summary>
public sealed class FinanzasApiFactoryAislada : FinanzasApiFactory;
