using System.Text.Json;
using Finanzas.Modules.Identidad.Domain;
using Finanzas.SharedKernel.Security;

namespace Finanzas.UnitTests.Identidad;

public sealed class UserProfileTests
{
    private static readonly DateTime Ahora = new(2026, 9, 15, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_normaliza_los_datos_y_registra_fechas_utc()
    {
        var userId = Guid.NewGuid();

        var perfil = UserProfile.Create(userId, "  Carlos ", " Rodríguez ", "   ", Ahora);

        perfil.UserId.Should().Be(userId);
        perfil.FirstName.Should().Be("Carlos");
        perfil.LastName.Should().Be("Rodríguez");
        perfil.Phone.Should().BeNull();
        perfil.CreatedAt.Should().Be(Ahora);
        perfil.UpdatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Update_conserva_la_fecha_de_creacion()
    {
        var perfil = UserProfile.Create(Guid.NewGuid(), "Ana", "Pérez", null, Ahora);

        perfil.Update("Ana María", "Pérez", "809-555-0101", Ahora.AddDays(1));

        perfil.CreatedAt.Should().Be(Ahora);
        perfil.UpdatedAt.Should().Be(Ahora.AddDays(1));
        perfil.Phone.Should().Be("809-555-0101");
    }

    [Fact]
    public void Rechaza_fechas_que_no_estan_en_utc()
    {
        var accion = () => UserProfile.Create(Guid.NewGuid(), "Ana", "Pérez", null, DateTime.Now);

        accion.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Requiere_un_usuario()
    {
        var accion = () => UserProfile.Create(Guid.Empty, "Ana", "Pérez", null, Ahora);

        accion.Should().Throw<ArgumentException>();
    }
}

public sealed class AuditLogTests
{
    private static readonly DateTime Ahora = new(2026, 9, 15, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_guarda_actor_objetivo_accion_y_valores_en_json()
    {
        var actor = Guid.NewGuid();
        var objetivo = Guid.NewGuid();

        var log = AuditLog.Create(AuditActions.UserRoleChanged, actor, objetivo, Ahora,
            new Dictionary<string, string?> { ["role"] = Roles.User },
            new Dictionary<string, string?> { ["role"] = Roles.Admin });

        log.ActorUserId.Should().Be(actor);
        log.TargetUserId.Should().Be(objetivo);
        log.Action.Should().Be("USER_ROLE_CHANGED");
        log.TimestampUtc.Should().Be(Ahora);
        JsonSerializer.Deserialize<Dictionary<string, string>>(log.OldValue!)!["role"].Should().Be("User");
        JsonSerializer.Deserialize<Dictionary<string, string>>(log.NewValue!)!["role"].Should().Be("Admin");
        log.Metadata.Should().BeNull();
    }

    [Theory]
    [InlineData("password")]
    [InlineData("newPassword")]
    [InlineData("PasswordHash")]
    [InlineData("securityStamp")]
    [InlineData("resetToken")]
    [InlineData("authCookie")]
    [InlineData("clientSecret")]
    public void Nunca_acepta_claves_con_informacion_sensible(string clave)
    {
        var accion = () => AuditLog.Create(AuditActions.UserPasswordReset, Guid.NewGuid(), Guid.NewGuid(), Ahora,
            metadata: new Dictionary<string, string?> { [clave] = "valor" });

        accion.Should().Throw<ArgumentException>().WithMessage("*sensible*");
    }

    [Fact]
    public void Acepta_claves_seguras_como_timestamp_o_email() =>
        AuditLog.Create(AuditActions.UserUpdated, null, Guid.NewGuid(), Ahora,
                newValue: new Dictionary<string, string?> { ["email"] = "a@b.com", ["timestamp"] = "x" })
            .NewValue.Should().Contain("a@b.com");

    [Fact]
    public void Requiere_fecha_utc()
    {
        var accion = () => AuditLog.Create(AuditActions.UserCreated, null, Guid.NewGuid(), DateTime.Now);

        accion.Should().Throw<ArgumentException>();
    }
}

public sealed class RolesTests
{
    [Theory]
    [InlineData("admin", "Admin")]
    [InlineData(" USER ", "User")]
    [InlineData("Admin", "Admin")]
    public void Normalize_devuelve_el_nombre_canonico(string entrada, string esperado) =>
        Roles.Normalize(entrada).Should().Be(esperado);

    [Theory]
    [InlineData("SuperAdmin")]
    [InlineData("")]
    [InlineData(null)]
    public void Normalize_rechaza_roles_inexistentes(string? entrada) =>
        Roles.Normalize(entrada).Should().BeNull();
}
