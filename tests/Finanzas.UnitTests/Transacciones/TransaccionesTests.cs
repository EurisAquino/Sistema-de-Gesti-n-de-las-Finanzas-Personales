using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Periodos;
using Finanzas.UnitTests.Common;

namespace Finanzas.UnitTests.Transacciones;

public sealed class TarjetaCreditoTests
{
    [Theory]
    [InlineData("4111 1111 1111 1111", true)]
    [InlineData("5500-0000-0000-0004", true)]
    [InlineData("4111111111111112", false)]
    [InlineData("1234", false)]
    [InlineData("4111 1111 1111 111A", false)]
    public void EsValida_verifica_longitud_y_digito_de_control(string numero, bool esperado) =>
        TarjetaCredito.EsValida(numero).Should().Be(esperado);

    [Fact]
    public void Enmascarar_conserva_solo_los_ultimos_cuatro_digitos() =>
        TarjetaCredito.Enmascarar("4111-1111-1111-1111").Should().Be("**** **** **** 1111");

    [Theory]
    [InlineData("**** **** **** 1111", true)]
    [InlineData(" **** **** **** 0004 ", true)]
    [InlineData("**** **** **** 11a1", false)]
    [InlineData("****************1111", false)]
    [InlineData("4111 1111 1111 1111", false)]
    [InlineData(null, false)]
    public void EsEnmascarada_reconoce_el_formato_persistido(string? numero, bool esperado) =>
        TarjetaCredito.EsEnmascarada(numero).Should().Be(esperado);

    [Fact]
    public void Enmascarar_rechaza_un_numero_invalido()
    {
        var accion = () => TarjetaCredito.Enmascarar("4111111111111112");

        accion.Should().Throw<ArgumentException>();
    }
}

public sealed class TransaccionTests
{
    private static readonly DateTime FechaRegistro = new(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Registrar_enmascara_la_tarjeta_y_deja_la_transaccion_activa()
    {
        var transaccion = Transaccion.Registrar(
            TipoTransaccion.Egreso, 1, 2, 3, new DateOnly(2026, 8, 31), 1_250.50m, "4111111111111111", "   ", FechaRegistro);

        transaccion.NumeroTarjeta.Should().Be("**** **** **** 1111");
        transaccion.Comentario.Should().BeNull();
        transaccion.Estado.Should().Be(EstadoTransaccion.Activa);
        transaccion.FechaRegistro.Should().Be(FechaRegistro);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Registrar_exige_un_monto_positivo(decimal monto)
    {
        var accion = () => Transaccion.Registrar(TipoTransaccion.Ingreso, 1, 1, 1, new DateOnly(2026, 8, 1), monto, null, null, FechaRegistro);

        accion.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Anular_una_transaccion_ya_anulada_devuelve_error()
    {
        var transaccion = Transaccion.Registrar(TipoTransaccion.Ingreso, 1, 1, 1, new DateOnly(2026, 8, 1), 100m, null, null, FechaRegistro);

        transaccion.Anular().IsSuccess.Should().BeTrue();
        var segundoIntento = transaccion.Anular();

        segundoIntento.IsSuccess.Should().BeFalse();
        segundoIntento.Error!.Code.Should().Be("transacciones.ya_anulada");
    }

    [Fact]
    public void Editar_cambia_los_datos_y_conserva_usuario_estado_y_fecha_de_registro()
    {
        var transaccion = Transaccion.Registrar(TipoTransaccion.Egreso, 7, 1, 1, new DateOnly(2026, 8, 1), 100m, null, "Original", FechaRegistro);
        var fechaModificacion = FechaRegistro.AddDays(3);

        var resultado = transaccion.Editar(TipoTransaccion.Ingreso, 4, 2, new DateOnly(2026, 8, 5), 250.75m, null, "  Corregida  ", fechaModificacion);

        resultado.IsSuccess.Should().BeTrue();
        transaccion.Should().BeEquivalentTo(new
        {
            Tipo = TipoTransaccion.Ingreso,
            UsuarioId = 7,
            ConceptoId = 4,
            TipoPagoId = 2,
            FechaTransaccion = new DateOnly(2026, 8, 5),
            Monto = 250.75m,
            Comentario = "Corregida",
            Estado = EstadoTransaccion.Activa,
            FechaRegistro,
            FechaModificacion = (DateTime?)fechaModificacion
        });
    }

    [Fact]
    public void Editar_conserva_la_tarjeta_enmascarada_reemplaza_una_nueva_y_rechaza_otra_enmascarada()
    {
        var transaccion = Transaccion.Registrar(TipoTransaccion.Egreso, 1, 1, 1, new DateOnly(2026, 8, 1), 100m, "4111111111111111", null, FechaRegistro);

        Editar(transaccion, "**** **** **** 1111").IsSuccess.Should().BeTrue();
        transaccion.NumeroTarjeta.Should().Be("**** **** **** 1111");

        var ajena = Editar(transaccion, "**** **** **** 9999");
        ajena.Error!.Code.Should().Be("transacciones.tarjeta_enmascarada");
        transaccion.NumeroTarjeta.Should().Be("**** **** **** 1111");

        Editar(transaccion, "5500 0000 0000 0004").IsSuccess.Should().BeTrue();
        transaccion.NumeroTarjeta.Should().Be("**** **** **** 0004");

        Editar(transaccion, " ").IsSuccess.Should().BeTrue();
        transaccion.NumeroTarjeta.Should().BeNull();
    }

    [Fact]
    public void Una_transaccion_anulada_no_se_puede_editar()
    {
        var transaccion = Transaccion.Registrar(TipoTransaccion.Egreso, 1, 1, 1, new DateOnly(2026, 8, 1), 100m, null, null, FechaRegistro);
        transaccion.Anular();

        var resultado = transaccion.Editar(TipoTransaccion.Egreso, 1, 1, new DateOnly(2026, 8, 1), 500m, null, null, FechaRegistro);

        resultado.Error!.Code.Should().Be("transacciones.anulada_no_editable");
        transaccion.Monto.Should().Be(100m);
        transaccion.FechaModificacion.Should().BeNull();
    }

    private static Finanzas.SharedKernel.Results.Result Editar(Transaccion transaccion, string? tarjeta) =>
        transaccion.Editar(transaccion.Tipo, transaccion.ConceptoId, transaccion.TipoPagoId, transaccion.FechaTransaccion, transaccion.Monto, tarjeta, null, FechaRegistro);
}

public sealed class EstadoLimiteEgresosTests
{
    private static readonly PeriodoCorte Periodo = PeriodoCorte.Crear(2026, 8, 31);

    [Fact]
    public void Sin_limite_configurado_no_se_evalua() =>
        EstadoLimiteEgresos.Calcular(0, 5_000m, Periodo).Nivel.Should().Be(NivelLimite.SinLimite);

    [Theory]
    [InlineData(5_000, NivelLimite.Normal)]
    [InlineData(8_000, NivelLimite.Alerta)]
    [InlineData(10_000, NivelLimite.Alerta)]
    [InlineData(10_000.01, NivelLimite.Excedido)]
    public void Calcula_el_nivel_segun_el_consumo(decimal totalEgresos, NivelLimite esperado) =>
        EstadoLimiteEgresos.Calcular(10_000m, totalEgresos, Periodo).Nivel.Should().Be(esperado);

    [Fact]
    public void Al_exceder_el_limite_el_disponible_es_negativo()
    {
        var estado = EstadoLimiteEgresos.Calcular(1_000m, 1_100m, Periodo);

        estado.Disponible.Should().Be(-100m);
        estado.PorcentajeUtilizado.Should().Be(110m);
        estado.PeriodoDesde.Should().Be(new DateOnly(2026, 8, 1));
        estado.PeriodoHasta.Should().Be(new DateOnly(2026, 8, 31));
    }
}

public sealed class RegistrarTransaccionValidatorTests
{
    private static readonly DateOnly Hoy = new(2026, 9, 15);
    private readonly RegistrarTransaccionValidator _validator = new(new FixedTimeProvider(new DateTimeOffset(2026, 9, 15, 10, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void Una_solicitud_completa_es_valida() =>
        _validator.Validate(SolicitudValida()).IsValid.Should().BeTrue();

    [Fact]
    public void La_fecha_no_puede_ser_futura() =>
        _validator.Validate(SolicitudValida() with { FechaTransaccion = Hoy.AddDays(1) })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(RegistrarTransaccionRequest.FechaTransaccion));

    [Fact]
    public void El_monto_admite_como_maximo_dos_decimales() =>
        _validator.Validate(SolicitudValida() with { Monto = 10.555m })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(RegistrarTransaccionRequest.Monto));

    [Fact]
    public void Un_numero_de_tarjeta_invalido_es_rechazado() =>
        _validator.Validate(SolicitudValida() with { NumeroTarjeta = "4111111111111112" })
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(RegistrarTransaccionRequest.NumeroTarjeta));

    private static RegistrarTransaccionRequest SolicitudValida() =>
        new(TipoTransaccion.Egreso, 1, 1, 1, Hoy, 1_500m, "4111 1111 1111 1111", "Compra del mes");
}

public sealed class ActualizarTransaccionValidatorTests
{
    private readonly ActualizarTransaccionValidator _validator = new(new FixedTimeProvider(new DateTimeOffset(2026, 9, 15, 10, 0, 0, TimeSpan.Zero)));

    [Theory]
    [InlineData(null)]
    [InlineData("**** **** **** 1111")]
    [InlineData("4111 1111 1111 1111")]
    public void Acepta_sin_tarjeta_la_enmascarada_registrada_o_un_numero_completo(string? tarjeta) =>
        _validator.Validate(SolicitudValida() with { NumeroTarjeta = tarjeta }).IsValid.Should().BeTrue();

    [Fact]
    public void Aplica_las_mismas_reglas_que_el_registro()
    {
        var resultado = _validator.Validate(SolicitudValida() with { FechaTransaccion = new DateOnly(2026, 9, 16), Monto = 10.555m, NumeroTarjeta = "4111 1111 1111 1112", ConceptoId = 0 });

        resultado.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo(
        [
            nameof(ActualizarTransaccionRequest.FechaTransaccion),
            nameof(ActualizarTransaccionRequest.Monto),
            nameof(ActualizarTransaccionRequest.NumeroTarjeta),
            nameof(ActualizarTransaccionRequest.ConceptoId)
        ]);
    }

    private static ActualizarTransaccionRequest SolicitudValida() =>
        new(TipoTransaccion.Egreso, 1, 1, new DateOnly(2026, 9, 10), 1_500m, null, "Corrección");
}
