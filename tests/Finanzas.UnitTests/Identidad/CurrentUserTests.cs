using System.Security.Claims;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Http;

namespace Finanzas.UnitTests.Identidad;

public sealed class CurrentUserTests
{
    [Fact]
    public void Lee_id_email_nombre_y_roles_de_los_claims()
    {
        var id = Guid.NewGuid();
        var currentUser = Crear(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id.ToString()),
            new Claim(ClaimTypes.Name, "crodriguez"),
            new Claim(ClaimTypes.Email, "carlos@example.com"),
            new Claim(ClaimTypes.Role, "Admin")
        ], authenticationType: "Identity.Application"));

        currentUser.IsAuthenticated.Should().BeTrue();
        currentUser.UserId.Should().Be(id);
        currentUser.UserName.Should().Be("crodriguez");
        currentUser.Email.Should().Be("carlos@example.com");
        currentUser.Roles.Should().BeEquivalentTo(["Admin"]);
        currentUser.IsAdmin.Should().BeTrue();
    }

    [Fact]
    public void Un_usuario_con_rol_user_no_es_administrador()
    {
        var currentUser = Crear(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, "User")
        ], authenticationType: "Identity.Application"));

        currentUser.IsAdmin.Should().BeFalse();
        currentUser.IsInRole("User").Should().BeTrue();
    }

    [Fact]
    public void Sin_autenticacion_no_expone_identidad_aunque_existan_claims()
    {
        // Una identidad sin tipo de autenticación no está autenticada: sus claims no se consideran confiables.
        var currentUser = Crear(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, "Admin")
        ]));

        currentUser.IsAuthenticated.Should().BeFalse();
        currentUser.IsAdmin.Should().BeFalse();
        currentUser.Roles.Should().BeEmpty();
        currentUser.Email.Should().BeNull();
        var leerId = () => currentUser.UserId;
        leerId.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("42", 42)]
    [InlineData("0", null)]
    [InlineData("-3", null)]
    [InlineData("abc", null)]
    [InlineData(null, null)]
    public void Lee_el_usuario_financiero_elegido_solo_si_es_un_identificador_valido(string? valor, int? esperado)
    {
        List<Claim> claims = [new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())];
        if (valor is not null)
        {
            claims.Add(new Claim(FinanzasClaimTypes.UsuarioFinanciero, valor));
        }

        Crear(new ClaimsIdentity(claims, authenticationType: "Identity.Application")).UsuarioFinancieroId.Should().Be(esperado);
    }

    [Fact]
    public void Sin_contexto_http_no_esta_autenticado() =>
        new CurrentUser(new HttpContextAccessor()).IsAuthenticated.Should().BeFalse();

    private static CurrentUser Crear(ClaimsIdentity identity) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } });
}
