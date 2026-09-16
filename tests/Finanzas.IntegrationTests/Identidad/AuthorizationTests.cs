using Finanzas.Modules.Identidad.Features.Admin.Users;
using Finanzas.Modules.Identidad.Features.Me;
using Finanzas.Modules.Identidad.Features.Shared;

namespace Finanzas.IntegrationTests.Identidad;

/// <summary>401 = sin sesión; 403 = con sesión pero sin permiso. La autorización se verifica en la API, no en el frontend.</summary>
public sealed class AuthorizationTests(FinanzasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/admin/users")]
    [InlineData("/api/me/profile")]
    [InlineData("/api/usuarios")]
    [InlineData("/api/transacciones")]
    [InlineData("/api/catalogos/tipos-pago")]
    public async Task Sin_sesion_los_endpoints_protegidos_devuelven_401(string url) =>
        (await factory.CrearCliente().GetAsync(url, Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Sin_sesion_crear_un_usuario_devuelve_401_y_no_403() =>
        (await factory.CrearCliente().PostJsonAsync("/api/admin/users", Cuentas.Solicitud()))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Theory]
    [InlineData("/api/admin/users")]
    [InlineData("/api/usuarios")]
    [InlineData("/api/transacciones")]
    [InlineData("/api/cortes")]
    public async Task Un_user_no_accede_a_endpoints_administrativos(string url)
    {
        var (client, _, _) = await UsuarioYOtraCuentaAsync();

        (await client.GetAsync(url, Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Un_user_no_puede_crear_usuarios()
    {
        var (client, _, _) = await UsuarioYOtraCuentaAsync();

        (await client.PostJsonAsync("/api/admin/users", Cuentas.Solicitud(Cuentas.Admin)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Un_user_no_puede_editar_usuarios()
    {
        var (client, _, otra) = await UsuarioYOtraCuentaAsync();

        (await client.PutJsonAsync($"/api/admin/users/{otra.Id}", new UpdateUserProfileRequest("X", "Y")))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Un_user_no_puede_cambiar_credenciales_ni_las_suyas()
    {
        var (client, propia, otra) = await UsuarioYOtraCuentaAsync();

        foreach (var id in new[] { propia.Id, otra.Id })
        {
            (await client.PatchJsonAsync($"/api/admin/users/{id}/credentials", new UpdateCredentialsRequest("nuevo@example.com", "nuevo_nombre")))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
    }

    [Fact]
    public async Task Un_user_no_puede_resetear_contrasenas()
    {
        var (client, _, otra) = await UsuarioYOtraCuentaAsync();

        (await client.PostJsonAsync($"/api/admin/users/{otra.Id}/reset-password", new ResetPasswordRequest(Cuentas.NuevaPassword())))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await Cuentas.LoginAsync(factory.CrearCliente(), otra.UserName, otra.Password)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Un_user_no_puede_cambiar_roles_ni_asignarse_admin()
    {
        var (client, propia, _) = await UsuarioYOtraCuentaAsync();

        (await client.PatchJsonAsync($"/api/admin/users/{propia.Id}/role", new ChangeRoleRequest("Admin")))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var admin = await factory.CrearClienteAdminAsync();
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{propia.Id}")).Role.Should().Be("User");
    }

    [Fact]
    public async Task Un_user_no_puede_activar_ni_desactivar_usuarios()
    {
        var (client, _, otra) = await UsuarioYOtraCuentaAsync();

        (await client.PatchAsync($"/api/admin/users/{otra.Id}/deactivate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.PatchAsync($"/api/admin/users/{otra.Id}/activate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var admin = await factory.CrearClienteAdminAsync();
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{otra.Id}")).IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Un_user_no_puede_consultar_la_informacion_de_otra_cuenta()
    {
        var (client, _, otra) = await UsuarioYOtraCuentaAsync();

        var response = await client.GetAsync($"/api/admin/users/{otra.Id}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync(Ct)).Should().NotContain(otra.UserName);
    }

    [Fact]
    public async Task Manipular_un_id_en_la_url_no_expone_el_perfil_de_otra_cuenta()
    {
        var (client, propia, otra) = await UsuarioYOtraCuentaAsync();

        // El endpoint de perfil ignora cualquier id enviado por el cliente: siempre usa la identidad autenticada.
        var perfil = await client.GetJsonAsync<MyProfileResponse>($"/api/me/profile?userId={otra.Id}&id={otra.Id}");

        perfil.Id.Should().Be(propia.Id);
        perfil.UserName.Should().Be(propia.UserName);
    }

    [Fact]
    public async Task Enviar_role_o_isActive_en_un_dto_de_perfil_no_modifica_permisos()
    {
        var (client, propia, _) = await UsuarioYOtraCuentaAsync();
        var sobrecarga = new { firstName = "Hacker", lastName = "Hacker", role = "Admin", isAdmin = true, isActive = true, passwordHash = "x" };

        (await client.PutJsonAsync($"/api/admin/users/{propia.Id}", sobrecarga)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var admin = await factory.CrearClienteAdminAsync();
        var actual = await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{propia.Id}");
        actual.Role.Should().Be("User");
        actual.FirstName.Should().Be("Nombre");
        (await client.GetAsync("/api/admin/users", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<(HttpClient Client, CuentaCreada Propia, CuentaCreada Otra)> UsuarioYOtraCuentaAsync()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var propia = await Cuentas.CrearAsync(admin);
        var otra = await Cuentas.CrearAsync(admin);
        return (await factory.CrearClienteAutenticadoAsync(propia.UserName, propia.Password), propia, otra);
    }
}
