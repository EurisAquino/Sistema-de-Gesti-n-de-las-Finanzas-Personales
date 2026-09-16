using Finanzas.Modules.Identidad.Features.Me;

namespace Finanzas.IntegrationTests.Identidad;

public sealed class ProfileTests(FinanzasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Un_user_consulta_su_perfil()
    {
        var cuenta = await Cuentas.CrearAsync(await factory.CrearClienteAdminAsync());
        var client = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);

        var response = await client.GetAsync("/api/me/profile", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.LeerAsync<MyProfileResponse>()).Should().BeEquivalentTo(new
        {
            cuenta.Id,
            cuenta.UserName,
            FirstName = "Nombre",
            LastName = "Apellido",
            Phone = "809-555-0101",
            Roles = new[] { "User" }
        });
    }

    [Fact]
    public async Task Cada_usuario_obtiene_solamente_su_propio_perfil()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Cuentas.CrearAsync(admin);
        var luis = await Cuentas.CrearAsync(admin);

        var perfilAna = await (await factory.CrearClienteAutenticadoAsync(ana.UserName, ana.Password)).GetJsonAsync<MyProfileResponse>("/api/me/profile");
        var perfilLuis = await (await factory.CrearClienteAutenticadoAsync(luis.UserName, luis.Password)).GetJsonAsync<MyProfileResponse>("/api/me/profile");

        perfilAna.Id.Should().Be(ana.Id);
        perfilLuis.Id.Should().Be(luis.Id);
    }

    [Fact]
    public async Task Sin_sesion_el_perfil_devuelve_401() =>
        (await factory.CrearCliente().GetAsync("/api/me/profile", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Un_admin_tambien_consulta_su_propio_perfil()
    {
        var perfil = await (await factory.CrearClienteAdminAsync()).GetJsonAsync<MyProfileResponse>("/api/me/profile");

        perfil.UserName.Should().Be(factory.AdminUserName);
        perfil.Roles.Should().BeEquivalentTo(["Admin"]);
    }
}
