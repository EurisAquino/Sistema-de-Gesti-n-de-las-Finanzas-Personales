using Finanzas.Modules.Identidad.Features.Admin.Users;
using Finanzas.Modules.Identidad.Features.Auth;
using Finanzas.Modules.Identidad.Features.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Finanzas.IntegrationTests.Infrastructure;

internal sealed record CuentaCreada(UserResponse Usuario, string Password)
{
    public Guid Id => Usuario.Id;

    public string UserName => Usuario.UserName;
}

/// <summary>Cuentas de prueba únicas por test, creadas a través de la API como lo haría un administrador.</summary>
internal static class Cuentas
{
    public const string Admin = "Admin";
    public const string User = "User";

    /// <summary>Contraseña aleatoria que cumple la política (mayúscula, minúscula, número y símbolo).</summary>
    public static string NuevaPassword() => $"Pw!{Guid.NewGuid():N}A1";

    public static string NuevoUserName() => $"u{Guid.NewGuid():N}"[..20];

    public static CreateUserRequest Solicitud(string role = User) =>
        Solicitud(NuevoUserName(), NuevaPassword(), role);

    public static CreateUserRequest Solicitud(string userName, string password, string role = User) =>
        new("Nombre", "Apellido", $"{userName}@example.com", userName, password, role, "809-555-0101");

    public static async Task<CuentaCreada> CrearAsync(HttpClient admin, string role = User)
    {
        var solicitud = Solicitud(role);
        var response = await admin.PostJsonAsync("/api/admin/users", solicitud);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return new CuentaCreada(await response.LeerAsync<UserResponse>(), solicitud.Password);
    }

    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string login, string password) =>
        client.PostJsonAsync("/api/auth/login", new LoginRequest(login, password));

    public static async Task<string> CodigoAsync(this HttpResponseMessage response) =>
        (await response.LeerAsync<ProblemDetails>()).Extensions["code"]!.ToString()!;
}
