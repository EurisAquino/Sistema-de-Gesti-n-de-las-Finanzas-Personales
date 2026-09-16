using Finanzas.Modules.Identidad;
using Finanzas.Modules.Identidad.Features.Admin.Users;
using Finanzas.Modules.Identidad.Features.Auth;
using Finanzas.Modules.Identidad.Features.Shared;

namespace Finanzas.IntegrationTests.Identidad;

/// <summary>
/// Usa una base propia en la que el administrador inicial es el único administrador del sistema.
/// Estas pruebas no crean otros administradores para no alterar esa condición.
/// </summary>
public sealed class LastAdminTests(FinanzasApiFactoryAislada factory) : IClassFixture<FinanzasApiFactoryAislada>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task No_se_puede_quitar_el_rol_admin_al_ultimo_administrador()
    {
        var (admin, adminId) = await AdminUnicoAsync();

        var response = await admin.PatchJsonAsync($"/api/admin/users/{adminId}/role", new ChangeRoleRequest("User"));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.CodigoAsync()).Should().Be("identidad.ultimo_administrador");
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{adminId}")).Role.Should().Be("Admin");
    }

    [Fact]
    public async Task No_se_puede_desactivar_al_ultimo_administrador_activo()
    {
        var (admin, adminId) = await AdminUnicoAsync();

        var response = await admin.PatchAsync($"/api/admin/users/{adminId}/deactivate", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{adminId}")).IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task No_se_puede_eliminar_al_ultimo_administrador()
    {
        var (admin, adminId) = await AdminUnicoAsync();

        var response = await admin.DeleteAsync($"/api/admin/users/{adminId}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await admin.GetAsync($"/api/admin/users/{adminId}", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task El_seed_es_idempotente_y_no_duplica_roles_ni_administradores()
    {
        var (admin, _) = await AdminUnicoAsync();

        await factory.Services.SeedIdentidadAsync(Ct);
        await factory.Services.SeedIdentidadAsync(Ct);

        (await admin.GetJsonAsync<List<UserResponse>>("/api/admin/users?role=Admin")).Should().ContainSingle();
        (await factory.ConsultarIdentidadAsync(db => Task.FromResult(db.Roles.Count()))).Should().Be(2);
    }

    private async Task<(HttpClient Admin, Guid AdminId)> AdminUnicoAsync()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var sesion = await admin.GetJsonAsync<CurrentUserResponse>("/api/auth/me");
        (await admin.GetJsonAsync<List<UserResponse>>("/api/admin/users?role=Admin&isActive=true"))
            .Should().ContainSingle("la base aislada solo tiene al administrador inicial");
        return (admin, sesion.Id);
    }
}
