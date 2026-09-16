using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Domain;
using Finanzas.Modules.Usuarios.Features;

namespace Finanzas.UnitTests.Usuarios;

public sealed class DocumentoIdentidadTests
{
    [Theory]
    [InlineData("001-1234567-8", TipoPersona.Fisica, true)]
    [InlineData("00112345678", TipoPersona.Fisica, true)]
    [InlineData("1-01-12345-6", TipoPersona.Juridica, true)]
    [InlineData("101123456", TipoPersona.Juridica, true)]
    [InlineData("101123456", TipoPersona.Fisica, false)]
    [InlineData("00112345678", TipoPersona.Juridica, false)]
    [InlineData("0011234567A", TipoPersona.Fisica, false)]
    [InlineData("", TipoPersona.Fisica, false)]
    public void EsValido_verifica_la_longitud_segun_el_tipo_de_persona(string documento, TipoPersona tipo, bool esperado) =>
        DocumentoIdentidad.EsValido(documento, tipo).Should().Be(esperado);

    [Fact]
    public void Normalizar_conserva_solo_los_digitos() =>
        DocumentoIdentidad.Normalizar("001-1234567-8").Should().Be("00112345678");
}

public sealed class UsuarioTests
{
    [Fact]
    public void Crear_guarda_la_cedula_normalizada()
    {
        var usuario = Usuario.Crear(" Ana Pérez ", "001-1234567-8", TipoPersona.Fisica, 25_000m, 15);

        usuario.Nombre.Should().Be("Ana Pérez");
        usuario.Cedula.Should().Be("00112345678");
        usuario.Activo.Should().BeTrue();
    }

    [Fact]
    public void Crear_rechaza_un_documento_invalido_para_el_tipo_de_persona()
    {
        var accion = () => Usuario.Crear("Empresa SRL", "001-1234567-8", TipoPersona.Juridica, 0, 31);

        accion.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Un_usuario_nuevo_no_tiene_cuenta_vinculada_y_se_puede_vincular_y_desvincular()
    {
        var usuario = Usuario.Crear("Ana Pérez", "001-1234567-8", TipoPersona.Fisica, 0, 31);
        var cuenta = Guid.NewGuid();

        usuario.CuentaId.Should().BeNull();
        usuario.VincularCuenta(cuenta);
        usuario.CuentaId.Should().Be(cuenta);
        usuario.VincularCuenta(null);
        usuario.CuentaId.Should().BeNull();
    }

    [Fact]
    public void No_acepta_un_identificador_de_cuenta_vacio()
    {
        var usuario = Usuario.Crear("Ana Pérez", "001-1234567-8", TipoPersona.Fisica, 0, 31);

        var accion = () => usuario.VincularCuenta(Guid.Empty);

        accion.Should().Throw<ArgumentException>();
    }
}

public sealed class VincularCuentaValidatorTests
{
    [Fact]
    public void Acepta_una_cuenta_o_null_para_desvincular()
    {
        var validator = new VincularCuentaValidator();

        validator.Validate(new VincularCuentaRequest(Guid.NewGuid())).IsValid.Should().BeTrue();
        validator.Validate(new VincularCuentaRequest(null)).IsValid.Should().BeTrue();
        validator.Validate(new VincularCuentaRequest(Guid.Empty)).IsValid.Should().BeFalse();
    }
}

public sealed class GuardarUsuarioValidatorTests
{
    private readonly GuardarUsuarioValidator _validator = new();

    [Fact]
    public void Una_solicitud_completa_es_valida() =>
        _validator.Validate(SolicitudValida()).IsValid.Should().BeTrue();

    [Fact]
    public void Una_persona_juridica_requiere_rnc_de_9_digitos()
    {
        var resultado = _validator.Validate(SolicitudValida() with { TipoPersona = TipoPersona.Juridica });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(GuardarUsuarioRequest.Cedula))
            .Which.ErrorMessage.Should().Contain("RNC");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void El_dia_de_corte_debe_estar_entre_1_y_31(int diaCorte) =>
        _validator.Validate(SolicitudValida() with { DiaCorte = diaCorte })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(GuardarUsuarioRequest.DiaCorte));

    [Fact]
    public void El_limite_de_egresos_no_puede_ser_negativo() =>
        _validator.Validate(SolicitudValida() with { LimiteEgresos = -1 })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(GuardarUsuarioRequest.LimiteEgresos));

    private static GuardarUsuarioRequest SolicitudValida() =>
        new("Ana Pérez", "001-1234567-8", TipoPersona.Fisica, 30_000m, 31);
}
