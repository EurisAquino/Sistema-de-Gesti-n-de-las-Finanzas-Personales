using System.Globalization;
using Finanzas.SharedKernel.Periodos;

namespace Finanzas.UnitTests.SharedKernel;

public sealed class PeriodoCorteTests
{
    [Theory]
    [InlineData(2026, 3, 31, "2026-03-01", "2026-03-31")]
    [InlineData(2026, 2, 31, "2026-02-01", "2026-02-28")]
    [InlineData(2026, 3, 15, "2026-02-16", "2026-03-15")]
    [InlineData(2026, 3, 30, "2026-03-01", "2026-03-30")]
    [InlineData(2026, 1, 10, "2025-12-11", "2026-01-10")]
    [InlineData(2024, 3, 29, "2024-03-01", "2024-03-29")]
    public void Crear_calcula_el_rango_del_periodo(int anio, int mes, int diaCorte, string desde, string hasta)
    {
        var periodo = PeriodoCorte.Crear(anio, mes, diaCorte);

        periodo.Desde.Should().Be(Fecha(desde));
        periodo.Hasta.Should().Be(Fecha(hasta));
    }

    [Theory]
    [InlineData("2026-03-15", 15, 2026, 3)]
    [InlineData("2026-03-16", 15, 2026, 4)]
    [InlineData("2026-12-20", 15, 2027, 1)]
    [InlineData("2026-01-31", 31, 2026, 1)]
    [InlineData("2026-02-28", 30, 2026, 2)]
    public void QueContiene_devuelve_el_periodo_al_que_pertenece_la_fecha(string fecha, int diaCorte, int anio, int mes)
    {
        var periodo = PeriodoCorte.QueContiene(Fecha(fecha), diaCorte);

        periodo.Anio.Should().Be(anio);
        periodo.Mes.Should().Be(mes);
        periodo.Contiene(Fecha(fecha)).Should().BeTrue();
    }

    [Fact]
    public void Los_periodos_consecutivos_no_se_solapan_ni_dejan_huecos()
    {
        for (var diaCorte = PeriodoCorte.DiaCorteMinimo; diaCorte <= PeriodoCorte.DiaCorteMaximo; diaCorte++)
        {
            var mes = new DateOnly(2024, 1, 1);
            for (var i = 0; i < 24; i++, mes = mes.AddMonths(1))
            {
                var actual = PeriodoCorte.Crear(mes.Year, mes.Month, diaCorte);
                var siguienteMes = mes.AddMonths(1);
                var siguiente = PeriodoCorte.Crear(siguienteMes.Year, siguienteMes.Month, diaCorte);

                siguiente.Desde.Should().Be(actual.Hasta.AddDays(1), $"día de corte {diaCorte}, período {mes:yyyy-MM}");
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Un_dia_de_corte_fuera_de_rango_es_rechazado(int diaCorte)
    {
        var accion = () => PeriodoCorte.Crear(2026, 1, diaCorte);

        accion.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static DateOnly Fecha(string valor) => DateOnly.ParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
