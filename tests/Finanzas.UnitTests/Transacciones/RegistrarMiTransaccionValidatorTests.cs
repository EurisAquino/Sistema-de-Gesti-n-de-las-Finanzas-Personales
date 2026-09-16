using Finanzas.Modules.Transacciones.Features;
using Finanzas.SharedKernel.Domain;
using Finanzas.UnitTests.Common;

namespace Finanzas.UnitTests.Transacciones;

public sealed class RegistrarMiTransaccionValidatorTests
{
    private readonly RegistrarMiTransaccionValidator _validator = new(new FixedTimeProvider(new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void Una_solicitud_completa_es_valida_sin_indicar_usuario() =>
        _validator.Validate(Valida()).IsValid.Should().BeTrue();

    [Fact]
    public void Aplica_las_mismas_reglas_que_el_registro_administrativo()
    {
        var resultado = _validator.Validate(Valida() with { FechaTransaccion = new DateOnly(2025, 6, 16), Monto = 0, NumeroTarjeta = "4111 1111 1111 1112" });

        resultado.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo(
            [nameof(RegistrarMiTransaccionRequest.FechaTransaccion), nameof(RegistrarMiTransaccionRequest.Monto), nameof(RegistrarMiTransaccionRequest.NumeroTarjeta)]);
    }

    private static RegistrarMiTransaccionRequest Valida() =>
        new(TipoTransaccion.Egreso, ConceptoId: 1, TipoPagoId: 1, new DateOnly(2025, 6, 10), 150m, NumeroTarjeta: null, Comentario: null);
}
