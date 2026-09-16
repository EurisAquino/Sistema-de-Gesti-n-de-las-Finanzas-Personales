using Finanzas.Modules.Identidad.Features.Admin.Users;
using Finanzas.Modules.Identidad.Features.Auth;

namespace Finanzas.UnitTests.Identidad;

public sealed class CreateUserValidatorTests
{
    private readonly CreateUserValidator _validator = new();

    [Fact]
    public void Una_solicitud_completa_es_valida() =>
        _validator.Validate(Valida()).IsValid.Should().BeTrue();

    [Theory]
    [InlineData("carlos")]
    [InlineData("carlos@")]
    [InlineData("carlos@example")]
    [InlineData("carlos @example.com")]
    public void Rechaza_correos_con_formato_invalido(string email) =>
        _validator.Validate(Valida() with { Email = email })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(CreateUserRequest.Email));

    [Theory]
    [InlineData("ab")]
    [InlineData("carlos rodriguez")]
    [InlineData("carlos<script>")]
    public void Rechaza_nombres_de_usuario_invalidos(string userName) =>
        _validator.Validate(Valida() with { UserName = userName })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(CreateUserRequest.UserName));

    [Theory]
    [InlineData("SuperAdmin")]
    [InlineData("")]
    public void Rechaza_roles_que_no_existen(string role) =>
        _validator.Validate(Valida() with { Role = role })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(CreateUserRequest.Role));

    [Fact]
    public void Acepta_el_rol_sin_distinguir_mayusculas() =>
        _validator.Validate(Valida() with { Role = "admin" }).IsValid.Should().BeTrue();

    [Fact]
    public void Requiere_nombre_apellido_y_una_contrasena_minima()
    {
        var resultado = _validator.Validate(Valida() with { FirstName = "", LastName = " ", Password = "Ab1!" });

        resultado.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo(
            [nameof(CreateUserRequest.FirstName), nameof(CreateUserRequest.LastName), nameof(CreateUserRequest.Password)]);
    }

    [Fact]
    public void Rechaza_telefonos_con_caracteres_no_permitidos() =>
        _validator.Validate(Valida() with { Phone = "809-555-ABCD" })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(CreateUserRequest.Phone));

    private static CreateUserRequest Valida() =>
        new("Carlos", "Rodríguez", "carlos@example.com", "crodriguez", "Temporal123!", "User", "809-555-0101");
}

public sealed class CredentialsAndRoleValidatorsTests
{
    [Fact]
    public void UpdateCredentials_valida_email_y_username()
    {
        var resultado = new UpdateCredentialsValidator().Validate(new UpdateCredentialsRequest("no-es-email", "a b"));

        resultado.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo(
            [nameof(UpdateCredentialsRequest.Email), nameof(UpdateCredentialsRequest.UserName)]);
    }

    [Fact]
    public void ChangeRole_solo_acepta_roles_del_sistema()
    {
        var validator = new ChangeRoleValidator();

        validator.Validate(new ChangeRoleRequest("User")).IsValid.Should().BeTrue();
        validator.Validate(new ChangeRoleRequest("Root")).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("Corta1!")]
    public void ResetPassword_exige_una_contrasena_de_longitud_minima(string password) =>
        new ResetPasswordValidator().Validate(new ResetPasswordRequest(password)).IsValid.Should().BeFalse();

    [Fact]
    public void UpdateUserProfile_requiere_nombre_y_apellido() =>
        new UpdateUserProfileValidator().Validate(new UpdateUserProfileRequest("", ""))
            .Errors.Should().HaveCount(2);
}

public sealed class LoginValidatorTests
{
    private readonly LoginValidator _validator = new();

    [Fact]
    public void Requiere_usuario_y_contrasena() =>
        _validator.Validate(new LoginRequest("", "")).Errors.Should().HaveCount(2);

    [Fact]
    public void Acepta_usuario_o_correo() =>
        _validator.Validate(new LoginRequest("carlos@example.com", "cualquiera")).IsValid.Should().BeTrue();

    [Fact]
    public void Limita_la_longitud_de_la_contrasena() =>
        _validator.Validate(new LoginRequest("carlos", new string('x', 129)))
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(LoginRequest.Password));
}
