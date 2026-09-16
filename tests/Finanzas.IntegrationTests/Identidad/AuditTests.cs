using Finanzas.Modules.Identidad.Domain;
using Finanzas.Modules.Identidad.Features.Admin.Users;
using Finanzas.Modules.Identidad.Features.Auth;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.IntegrationTests.Identidad;

public sealed class AuditTests(FinanzasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Crear_un_usuario_registra_USER_CREATED_con_el_administrador_como_actor()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var adminId = (await admin.GetJsonAsync<CurrentUserResponse>("/api/auth/me")).Id;

        var cuenta = await Cuentas.CrearAsync(admin);

        var log = (await LogsAsync(cuenta.Id)).Should().ContainSingle(l => l.Action == AuditActions.UserCreated).Subject;
        log.ActorUserId.Should().Be(adminId);
        log.TimestampUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        log.NewValue.Should().Contain(cuenta.UserName).And.Contain("\"role\":\"User\"");
    }

    [Fact]
    public async Task Editar_perfil_y_credenciales_registra_valores_anteriores_y_nuevos()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var nuevoUserName = Cuentas.NuevoUserName();

        await admin.PutJsonAsync($"/api/admin/users/{cuenta.Id}", new UpdateUserProfileRequest("Carlos", "Apellido", null));
        await admin.PatchJsonAsync($"/api/admin/users/{cuenta.Id}/credentials", new UpdateCredentialsRequest($"{nuevoUserName}@example.com", nuevoUserName));

        var logs = await LogsAsync(cuenta.Id);
        var perfil = logs.Should().ContainSingle(l => l.Action == AuditActions.UserUpdated).Subject;
        perfil.OldValue.Should().Contain("Nombre");
        perfil.NewValue.Should().Contain("Carlos");
        var credenciales = logs.Should().ContainSingle(l => l.Action == AuditActions.UserCredentialsUpdated).Subject;
        credenciales.OldValue.Should().Contain(cuenta.UserName);
        credenciales.NewValue.Should().Contain(nuevoUserName);
    }

    [Fact]
    public async Task Cambiar_el_rol_registra_USER_ROLE_CHANGED()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        await admin.PatchJsonAsync($"/api/admin/users/{cuenta.Id}/role", new ChangeRoleRequest("Admin"));

        var log = (await LogsAsync(cuenta.Id)).Should().ContainSingle(l => l.Action == AuditActions.UserRoleChanged).Subject;
        log.OldValue.Should().Be("{\"role\":\"User\"}");
        log.NewValue.Should().Be("{\"role\":\"Admin\"}");
    }

    [Fact]
    public async Task Resetear_la_contrasena_registra_USER_PASSWORD_RESET_sin_la_contrasena()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var nueva = Cuentas.NuevaPassword();

        await admin.PostJsonAsync($"/api/admin/users/{cuenta.Id}/reset-password", new ResetPasswordRequest(nueva));

        var log = (await LogsAsync(cuenta.Id)).Should().ContainSingle(l => l.Action == AuditActions.UserPasswordReset).Subject;
        $"{log.OldValue}{log.NewValue}{log.Metadata}".Should().NotContain(nueva);
    }

    [Fact]
    public async Task Desactivar_y_activar_registran_su_accion()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        await admin.PatchAsync($"/api/admin/users/{cuenta.Id}/deactivate", null, Ct);
        await admin.PatchAsync($"/api/admin/users/{cuenta.Id}/activate", null, Ct);

        (await LogsAsync(cuenta.Id)).Select(l => l.Action).Should().ContainInOrder(
            AuditActions.UserCreated, AuditActions.UserDeactivated, AuditActions.UserActivated);
    }

    [Fact]
    public async Task La_auditoria_y_los_logs_nunca_contienen_contrasenas_hashes_tokens_ni_cookies()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var nueva = Cuentas.NuevaPassword();
        var login = await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.UserName, cuenta.Password);
        var cookie = login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("finanzas.auth=", StringComparison.Ordinal));
        var valorCookie = cookie.Split(';')[0]["finanzas.auth=".Length..];

        await admin.PutJsonAsync($"/api/admin/users/{cuenta.Id}", new UpdateUserProfileRequest("Otro", "Nombre"));
        await admin.PatchJsonAsync($"/api/admin/users/{cuenta.Id}/role", new ChangeRoleRequest("Admin"));
        await admin.PostJsonAsync($"/api/admin/users/{cuenta.Id}/reset-password", new ResetPasswordRequest(nueva));
        await admin.PatchAsync($"/api/admin/users/{cuenta.Id}/deactivate", null, Ct);

        var secretos = await factory.ConsultarIdentidadAsync(db => db.Users
            .Where(u => u.Id == cuenta.Id)
            .Select(u => new { u.PasswordHash, u.SecurityStamp })
            .SingleAsync(Ct));
        var sensibles = new[] { cuenta.Password, nueva, secretos.PasswordHash!, secretos.SecurityStamp!, valorCookie, factory.AdminPassword };

        var auditoria = string.Join("|", (await LogsAsync(cuenta.Id)).Select(l => $"{l.Action}{l.OldValue}{l.NewValue}{l.Metadata}"));
        auditoria.Should().NotBeEmpty();
        auditoria.Should().NotContainEquivalentOf("password\"").And.NotContainEquivalentOf("hash").And.NotContainEquivalentOf("token");

        var logs = factory.Logs.Contenido;
        foreach (var sensible in sensibles)
        {
            auditoria.Should().NotContain(sensible);
            logs.Should().NotContain(sensible);
        }
    }

    private Task<List<AuditLog>> LogsAsync(Guid targetUserId) =>
        factory.ConsultarIdentidadAsync(db => db.AuditLogs
            .AsNoTracking()
            .Where(l => l.TargetUserId == targetUserId)
            .OrderBy(l => l.TimestampUtc)
            .ToListAsync(Ct));
}
