using Finanzas.Modules.Identidad.Features.Admin.Users;
using Finanzas.Modules.Identidad.Features.Auth;
using Finanzas.Modules.Identidad.Features.Shared;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.IntegrationTests.Identidad;

public sealed class AdminUsersTests(FinanzasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admin_lista_y_filtra_usuarios()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        var todos = await admin.GetJsonAsync<List<UserResponse>>("/api/admin/users");
        var filtrados = await admin.GetJsonAsync<List<UserResponse>>($"/api/admin/users?search={cuenta.UserName}&isActive=true&role=User");

        todos.Should().Contain(u => u.Id == cuenta.Id);
        filtrados.Should().ContainSingle().Which.Id.Should().Be(cuenta.Id);
        (await admin.GetJsonAsync<List<UserResponse>>($"/api/admin/users?search={cuenta.UserName}&role=Admin")).Should().BeEmpty();
    }

    [Fact]
    public async Task Admin_consulta_un_usuario_por_id()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{cuenta.Id}")).Should().BeEquivalentTo(cuenta.Usuario);
        (await admin.GetAsync($"/api/admin/users/{Guid.NewGuid()}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Admin_crea_un_usuario_y_obtiene_201_con_una_representacion_segura()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var solicitud = Cuentas.Solicitud();

        var response = await admin.PostJsonAsync("/api/admin/users", solicitud);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadAsStringAsync(Ct);
        json.Should().NotContain(solicitud.Password).And.NotContainEquivalentOf("passwordHash").And.NotContainEquivalentOf("securityStamp");
        var creado = await response.LeerAsync<UserResponse>();
        response.Headers.Location!.OriginalString.Should().EndWith($"/api/admin/users/{creado.Id}");
        creado.Should().BeEquivalentTo(new
        {
            solicitud.UserName,
            solicitud.Email,
            solicitud.FirstName,
            solicitud.LastName,
            Role = "User",
            IsActive = true,
            IsLockedOut = false
        });
    }

    [Fact]
    public async Task Crear_un_usuario_con_email_duplicado_devuelve_409()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var existente = await Cuentas.CrearAsync(admin);

        var response = await admin.PostJsonAsync("/api/admin/users", Cuentas.Solicitud() with { Email = existente.Usuario.Email.ToUpperInvariant() });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.CodigoAsync()).Should().Be("identidad.email_duplicado");
    }

    [Fact]
    public async Task Crear_un_usuario_con_username_duplicado_devuelve_409()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var existente = await Cuentas.CrearAsync(admin);

        var response = await admin.PostJsonAsync("/api/admin/users", Cuentas.Solicitud() with { UserName = existente.UserName });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.CodigoAsync()).Should().Be("identidad.username_duplicado");
    }

    [Fact]
    public async Task Crear_un_usuario_con_rol_inexistente_o_contrasena_debil_devuelve_400_sin_crear_nada()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var conRolInvalido = Cuentas.Solicitud() with { Role = "SuperAdmin" };
        var conPasswordDebil = Cuentas.Solicitud() with { Password = "solominusculas" };

        (await admin.PostJsonAsync("/api/admin/users", conRolInvalido)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var debil = await admin.PostJsonAsync("/api/admin/users", conPasswordDebil);

        debil.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await debil.CodigoAsync()).Should().Be("identidad.password_invalida");
        (await admin.GetJsonAsync<List<UserResponse>>($"/api/admin/users?search={conPasswordDebil.UserName}")).Should().BeEmpty();
    }

    [Fact]
    public async Task Crear_un_usuario_con_campos_no_permitidos_es_rechazado()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var userName = Cuentas.NuevoUserName();
        var sobrecarga = new
        {
            firstName = "Carlos",
            lastName = "Rodríguez",
            email = $"{userName}@example.com",
            userName,
            password = Cuentas.NuevaPassword(),
            role = "User",
            passwordHash = "AQAAAAIAAYagAAAAE...",
            isAdmin = true
        };

        (await admin.PostJsonAsync("/api/admin/users", sobrecarga)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.GetJsonAsync<List<UserResponse>>($"/api/admin/users?search={userName}")).Should().BeEmpty();
    }

    [Fact]
    public async Task Admin_edita_el_perfil()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        var response = await admin.PutJsonAsync($"/api/admin/users/{cuenta.Id}", new UpdateUserProfileRequest("Carlos", "Rodríguez", "809-000-0000"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.LeerAsync<UserResponse>()).Should().BeEquivalentTo(new
        {
            FirstName = "Carlos",
            LastName = "Rodríguez",
            Phone = "809-000-0000",
            cuenta.UserName,
            Role = "User"
        });
    }

    [Fact]
    public async Task Un_dto_de_perfil_con_role_o_isActive_es_rechazado_y_no_cambia_nada()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var sobrecarga = new { firstName = "Otro", lastName = "Nombre", role = "Admin", isActive = false };

        (await admin.PutJsonAsync($"/api/admin/users/{cuenta.Id}", sobrecarga)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{cuenta.Id}")).Should().BeEquivalentTo(new
        {
            FirstName = "Nombre",
            Role = "User",
            IsActive = true
        });
    }

    [Fact]
    public async Task Admin_cambia_email_y_username_y_la_cuenta_inicia_sesion_con_las_nuevas_credenciales()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var nuevoUserName = Cuentas.NuevoUserName();
        var sesionAnterior = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);

        var response = await admin.PatchJsonAsync($"/api/admin/users/{cuenta.Id}/credentials",
            new UpdateCredentialsRequest($"{nuevoUserName}@example.com", nuevoUserName));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.LeerAsync<UserResponse>()).Should().BeEquivalentTo(new { UserName = nuevoUserName, Email = $"{nuevoUserName}@example.com" });
        (await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.UserName, cuenta.Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Cuentas.LoginAsync(factory.CrearCliente(), nuevoUserName, cuenta.Password)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await sesionAnterior.GetAsync("/api/auth/me", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cambiar_credenciales_a_un_email_de_otra_cuenta_devuelve_409()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var otra = await Cuentas.CrearAsync(admin);

        var response = await admin.PatchJsonAsync($"/api/admin/users/{cuenta.Id}/credentials",
            new UpdateCredentialsRequest(otra.Usuario.Email, cuenta.UserName));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Admin_cambia_el_rol_y_la_nueva_sesion_refleja_los_permisos()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var sesionAnterior = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);

        var response = await admin.PatchJsonAsync($"/api/admin/users/{cuenta.Id}/role", new ChangeRoleRequest("admin"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.LeerAsync<UserResponse>()).Role.Should().Be("Admin");
        (await sesionAnterior.GetAsync("/api/auth/me", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var nuevaSesion = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);
        (await nuevaSesion.GetJsonAsync<CurrentUserResponse>("/api/auth/me")).Roles.Should().BeEquivalentTo(["Admin"]);
        (await nuevaSesion.GetAsync("/api/admin/users", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Un_admin_puede_quitarse_el_rol_si_quedan_otros_administradores_activos()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var segundoAdmin = await Cuentas.CrearAsync(admin, Cuentas.Admin);
        var client = await factory.CrearClienteAutenticadoAsync(segundoAdmin.UserName, segundoAdmin.Password);

        var response = await client.PatchJsonAsync($"/api/admin/users/{segundoAdmin.Id}/role", new ChangeRoleRequest("User"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{segundoAdmin.Id}")).Role.Should().Be("User");
    }

    [Fact]
    public async Task Cambiar_a_un_rol_inexistente_devuelve_400()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        (await admin.PatchJsonAsync($"/api/admin/users/{cuenta.Id}/role", new ChangeRoleRequest("Root")))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Admin_resetea_la_contrasena_y_desbloquea_la_cuenta()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var client = factory.CrearCliente();
        for (var intento = 0; intento < 5; intento++)
        {
            await Cuentas.LoginAsync(client, cuenta.UserName, "Incorrecta123!");
        }

        var nueva = Cuentas.NuevaPassword();
        var response = await admin.PostJsonAsync($"/api/admin/users/{cuenta.Id}/reset-password", new ResetPasswordRequest(nueva));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Cuentas.LoginAsync(client, cuenta.UserName, cuenta.Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Cuentas.LoginAsync(client, cuenta.UserName, nueva)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_desactiva_y_activa_un_usuario()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        (await admin.PatchAsync($"/api/admin/users/{cuenta.Id}/deactivate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{cuenta.Id}")).IsActive.Should().BeFalse();
        (await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.UserName, cuenta.Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        (await admin.PatchAsync($"/api/admin/users/{cuenta.Id}/activate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await admin.GetJsonAsync<UserResponse>($"/api/admin/users/{cuenta.Id}")).IsActive.Should().BeTrue();
        (await Cuentas.LoginAsync(factory.CrearCliente(), cuenta.UserName, cuenta.Password)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Un_admin_no_puede_desactivarse_ni_eliminarse_a_si_mismo()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var sesion = await admin.GetJsonAsync<CurrentUserResponse>("/api/auth/me");

        var desactivar = await admin.PatchAsync($"/api/admin/users/{sesion.Id}/deactivate", null, Ct);
        var eliminar = await admin.DeleteAsync($"/api/admin/users/{sesion.Id}", Ct);

        desactivar.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await desactivar.CodigoAsync()).Should().Be("identidad.auto_desactivacion");
        eliminar.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await eliminar.CodigoAsync()).Should().Be("identidad.auto_eliminacion");
    }

    [Fact]
    public async Task Admin_elimina_un_usuario_y_su_perfil()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);

        (await admin.DeleteAsync($"/api/admin/users/{cuenta.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await admin.GetAsync($"/api/admin/users/{cuenta.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await factory.ConsultarIdentidadAsync(db => db.UserProfiles.AnyAsync(p => p.UserId == cuenta.Id, Ct))).Should().BeFalse();
    }

    [Fact]
    public async Task Las_respuestas_nunca_contienen_el_hash_ni_el_security_stamp()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var client = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);
        var secretos = await factory.ConsultarIdentidadAsync(db => db.Users
            .Where(u => u.Id == cuenta.Id)
            .Select(u => new { u.PasswordHash, u.SecurityStamp, u.ConcurrencyStamp })
            .SingleAsync(Ct));

        var respuestas = new[]
        {
            await admin.GetStringAsync("/api/admin/users", Ct),
            await admin.GetStringAsync($"/api/admin/users/{cuenta.Id}", Ct),
            await client.GetStringAsync("/api/auth/me", Ct),
            await client.GetStringAsync("/api/me/profile", Ct)
        };

        foreach (var json in respuestas)
        {
            json.Should().NotContain(secretos.PasswordHash!).And.NotContain(secretos.SecurityStamp!).And.NotContain(secretos.ConcurrencyStamp!);
            json.Should().NotContainEquivalentOf("passwordHash").And.NotContainEquivalentOf("securityStamp");
        }
    }
}
