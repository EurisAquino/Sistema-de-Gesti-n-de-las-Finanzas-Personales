using Finanzas.Modules.Cortes.Domain;
using Finanzas.SharedKernel.Periodos;

namespace Finanzas.UnitTests.Cortes;

public sealed class CorteMensualTests
{
    private static readonly DateTime FechaProceso = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Procesar_calcula_el_balance_al_corte()
    {
        var periodo = PeriodoCorte.Crear(2026, 8, 31);

        var corte = CorteMensual.Procesar(7, periodo, balanceInicial: 5_000m, totalIngresos: 40_000m, totalEgresos: 32_500m, FechaProceso);

        corte.BalanceAlCorte.Should().Be(12_500m);
        corte.Anio.Should().Be(2026);
        corte.Mes.Should().Be(8);
        corte.FechaDesde.Should().Be(new DateOnly(2026, 8, 1));
        corte.FechaCorte.Should().Be(new DateOnly(2026, 8, 31));
    }

    [Fact]
    public void El_balance_puede_ser_negativo_cuando_los_egresos_superan_lo_disponible() =>
        CorteMensual.Procesar(1, PeriodoCorte.Crear(2026, 8, 31), 0m, 1_000m, 1_500m, FechaProceso)
            .BalanceAlCorte.Should().Be(-500m);

    [Fact]
    public void SiguientePeriodo_avanza_al_mes_siguiente_incluso_al_cambiar_de_anio() =>
        CorteMensual.Procesar(1, PeriodoCorte.Crear(2025, 12, 31), 0m, 0m, 0m, FechaProceso)
            .SiguientePeriodo().Should().Be((2026, 1));

    [Fact]
    public void Procesar_rechaza_un_periodo_invertido()
    {
        var periodo = PeriodoCorte.Crear(2026, 8, 31) with { Desde = new DateOnly(2026, 9, 5) };

        var accion = () => CorteMensual.Procesar(1, periodo, 0m, 0m, 0m, FechaProceso);

        accion.Should().Throw<ArgumentException>();
    }
}
