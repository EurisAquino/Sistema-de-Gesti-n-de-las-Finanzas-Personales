using Finanzas.Modules.Identidad.Features.Auth;
using Finanzas.Modules.Identidad.Features.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Finanzas.IntegrationTests.Identidad;

public sealed class AuthenticationTests(FinanzasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_correcto_devuelve_200_y_una_cookie_segura()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        var response = await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.UserName, cuenta.Password);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var sesion = await response.LeerAsync<CurrentUserResponse>();
        sesion.Should().BeEquivalentTo(new { cuenta.Id, cuenta.UserName, Roles = new[] { "User" } });

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("finanzas.auth=", StringComparison.Ordinal));
        cookie.Should().ContainEquivalentOf("httponly").And.ContainEquivalentOf("secure").And.ContainEquivalentOf("samesite=strict");
    }

    [Fact]
    public async Task Login_con_el_correo_tambien_es_valido()
    {
        var cuenta = await Cuentas.CrearAsync(await factory.CrearClienteAdminAsync());

        (await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.Usuario.Email, cuenta.Password))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_con_contrasena_incorrecta_devuelve_401()
    {
        var cuenta = await Cuentas.CrearAsync(await factory.CrearClienteAdminAsync());

        var response = await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.UserName, "Incorrecta123!");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.CodigoAsync()).Should().Be("auth.credenciales_invalidas");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    public async Task Login_con_usuario_inexistente_responde_igual_que_una_contrasena_incorrecta()
    {
        var cuenta = await Cuentas.CrearAsync(await factory.CrearClienteAdminAsync());
        var client = factory.CrearCliente();

        var inexistente = await Cuentas.LoginAsync(client, $"nadie{Guid.NewGuid():N}", "Incorrecta123!");
        var incorrecta = await Cuentas.LoginAsync(client, cuenta.UserName, "Incorrecta123!");

        inexistente.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        // Mismo contrato de error (solo cambia el traceId de cada solicitud): no se revela si la cuenta existe.
        var problemaInexistente = await inexistente.LeerAsync<ProblemDetails>();
        var problemaIncorrecta = await incorrecta.LeerAsync<ProblemDetails>();
        problemaInexistente.Should().BeEquivalentTo(new { problemaIncorrecta.Status, problemaIncorrecta.Title, problemaIncorrecta.Detail });
        problemaInexistente.Extensions["code"]!.ToString().Should().Be("auth.credenciales_invalidas");
        problemaIncorrecta.Extensions["code"]!.ToString().Should().Be("auth.credenciales_invalidas");
    }

    [Fact]
    public async Task Un_usuario_desactivado_no_puede_iniciar_sesion_aunque_la_contrasena_sea_correcta()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        (await admin.PatchAsync($"/api/admin/users/{cuenta.Id}/deactivate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.UserName, cuenta.Password);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.CodigoAsync()).Should().Be("auth.credenciales_invalidas");
    }

    [Fact]
    public async Task Tras_varios_intentos_fallidos_la_cuenta_se_bloquea_incluso_con_la_contrasena_correcta()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var client = factory.CrearCliente();

        for (var intento = 0; intento < 5; intento++)
        {
            (await Cuentas.LoginAsync(client, cuenta.UserName, "Incorrecta123!")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var response = await Cuentas.LoginAsync(client, cuenta.UserName, cuenta.Password);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{cuenta.Id}")).IsLockedOut.Should().BeTrue();
    }

    [Fact]
    public async Task Logout_cierra_la_sesion()
    {
        var cuenta = await Cuentas.CrearAsync(await factory.CrearClienteAdminAsync());
        var client = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);

        (await client.PostAsync("/api/auth/logout", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await client.GetAsync("/api/auth/me", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_autenticado_devuelve_la_sesion_sin_datos_internos()
    {
        var cuenta = await Cuentas.CrearAsync(await factory.CrearClienteAdminAsync());
        var client = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);

        var response = await client.GetAsync("/api/auth/me", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync(Ct);
        json.Should().NotContainEquivalentOf("passwordHash").And.NotContainEquivalentOf("securityStamp").And.NotContainEquivalentOf("concurrencyStamp");
        (await response.LeerAsync<CurrentUserResponse>()).Should().BeEquivalentTo(new
        {
            cuenta.Id,
            cuenta.UserName,
            FirstName = "Nombre",
            LastName = "Apellido",
            Roles = new[] { "User" }
        });
    }

    [Fact]
    public async Task Me_sin_sesion_devuelve_401() =>
        (await factory.CrearCliente().GetAsync("/api/auth/me", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Desactivar_una_cuenta_revoca_su_sesion_abierta()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var client = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);
        (await client.GetAsync("/api/me/profile", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);

        await admin.PatchAsync($"/api/admin/users/{cuenta.Id}/deactivate", null, Ct);

        (await client.GetAsync("/api/me/profile", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Una_solicitud_que_modifica_estado_sin_token_anti_csrf_es_rechazada()
    {
        var cuenta = await Cuentas.CrearAsync(await factory.CrearClienteAdminAsync());

        var response = await Cuentas.LoginAsync(factory.CrearClienteSinCsrf(), cuenta.UserName, cuenta.Password);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.CodigoAsync()).Should().Be("auth.csrf_invalido");
    }

    [Fact]
    public async Task El_login_valida_los_datos_de_entrada()
    {
        var response = await Cuentas.LoginAsync(factory.CrearCliente(), "", "");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
