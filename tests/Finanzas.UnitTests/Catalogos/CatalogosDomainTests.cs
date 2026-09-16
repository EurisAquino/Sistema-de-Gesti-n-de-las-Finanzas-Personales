using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Catalogos.Features.CatalogosSimples;
using Finanzas.Modules.Catalogos.Features.Egresos;

namespace Finanzas.UnitTests.Catalogos;

public sealed class CatalogosDomainTests
{
    [Fact]
    public void Crear_un_catalogo_simple_normaliza_la_descripcion_y_lo_deja_activo()
    {
        var tipoPago = TipoPago.Crear("  Transferencia  ", PropietarioCatalogo.Global, creadoPorCuentaId: null);

        tipoPago.Descripcion.Should().Be("Transferencia");
        tipoPago.Activo.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_catalogo_simple_requiere_descripcion(string descripcion)
    {
        var accion = () => RenglonEgreso.Crear(descripcion, PropietarioCatalogo.Global, null);

        accion.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CambiarEstado_desactiva_y_reactiva_el_catalogo()
    {
        var tipo = TipoEgreso.Crear("Inversión", PropietarioCatalogo.Global, null);

        tipo.CambiarEstado(false);
        tipo.Activo.Should().BeFalse();

        tipo.CambiarEstado(true);
        tipo.Activo.Should().BeTrue();
    }

    [Fact]
    public void Un_egreso_requiere_referencias_validas()
    {
        var accion = () => Egreso.Crear(tipoEgresoId: 0, renglonEgresoId: 1, tipoPagoDefectoId: 1, "Supermercado", PropietarioCatalogo.Global, null);

        accion.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void El_validador_de_catalogo_rechaza_descripciones_demasiado_largas()
    {
        var resultado = new GuardarCatalogoSimpleValidator().Validate(
            new GuardarCatalogoSimpleRequest(new string('x', CatalogoSimple.DescripcionMaxLength + 1)));

        resultado.IsValid.Should().BeFalse();
        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(GuardarCatalogoSimpleRequest.Descripcion));
    }

    [Fact]
    public void El_validador_de_egreso_exige_todas_las_referencias()
    {
        var resultado = new GuardarEgresoValidator().Validate(new GuardarEgresoRequest(0, 0, 0, "Colmado"));

        resultado.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo(
            nameof(GuardarEgresoRequest.TipoEgresoId),
            nameof(GuardarEgresoRequest.RenglonEgresoId),
            nameof(GuardarEgresoRequest.TipoPagoDefectoId));
    }
}

public sealed class PropiedadCatalogoTests
{
    private const int Ana = 1;
    private const int Luis = 2;

    /// <summary>Ana y Luis son usuarios financieros distintos que comparten la misma cuenta de acceso.</summary>
    private static readonly Guid CuentaCompartida = Guid.NewGuid();

    [Fact]
    public void Un_catalogo_global_lo_ven_todos_pero_solo_lo_modifica_un_administrador()
    {
        var global = TipoPago.Crear("Efectivo", PropietarioCatalogo.Global, creadoPorCuentaId: null);

        global.EsGlobal().Should().BeTrue();
        global.EsVisiblePara(Ana).Should().BeTrue();
        global.EsVisiblePara(null).Should().BeTrue();
        global.PuedeModificar(Ana, esAdmin: false).Should().BeFalse();
        global.PuedeModificar(null, esAdmin: true).Should().BeTrue();
    }

    [Fact]
    public void Un_catalogo_personal_solo_lo_ven_y_modifican_su_usuario_o_un_administrador_aunque_otro_comparta_la_cuenta()
    {
        var personal = Ingreso.Crear(1, "Freelance", "Cliente A", PropietarioCatalogo.Personal(CuentaCompartida, Ana), creadoPorCuentaId: CuentaCompartida);

        personal.EsGlobal().Should().BeFalse();
        personal.PropietarioCuentaId.Should().Be(CuentaCompartida);
        personal.PropietarioUsuarioId.Should().Be(Ana);
        personal.EsVisiblePara(Ana).Should().BeTrue();
        personal.EsVisiblePara(Luis).Should().BeFalse();
        personal.EsVisiblePara(null).Should().BeFalse();
        personal.PuedeModificar(Ana, esAdmin: false).Should().BeTrue();
        personal.PuedeModificar(Luis, esAdmin: false).Should().BeFalse();
        personal.PuedeModificar(null, esAdmin: true).Should().BeTrue();
        personal.CreadoPorCuentaId.Should().Be(CuentaCompartida);
    }

    [Fact]
    public void Un_catalogo_personal_debe_indicar_cuenta_usuario_y_creador_validos()
    {
        var sinCreador = () => Egreso.Crear(1, 1, 1, "Gimnasio", PropietarioCatalogo.Personal(CuentaCompartida, Ana), creadoPorCuentaId: null);
        var cuentaVacia = () => TipoEgreso.Crear("Ahorro", PropietarioCatalogo.Personal(Guid.Empty, Ana), CuentaCompartida);
        var sinUsuario = () => TipoEgreso.Crear("Ahorro", new PropietarioCatalogo(CuentaCompartida, null), CuentaCompartida);
        var usuarioInvalido = () => TipoEgreso.Crear("Ahorro", PropietarioCatalogo.Personal(CuentaCompartida, 0), CuentaCompartida);

        sinCreador.Should().Throw<ArgumentException>();
        cuentaVacia.Should().Throw<ArgumentException>();
        sinUsuario.Should().Throw<ArgumentException>();
        usuarioInvalido.Should().Throw<ArgumentException>();
    }
}
