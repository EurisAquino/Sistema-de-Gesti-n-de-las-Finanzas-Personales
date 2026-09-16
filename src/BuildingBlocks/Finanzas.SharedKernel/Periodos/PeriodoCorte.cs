namespace Finanzas.SharedKernel.Periodos;

/// <summary>
/// Período contable mensual de un usuario. Inicia el día siguiente al corte del mes anterior
/// y termina en la fecha de corte del mes (ajustada al último día cuando el mes es más corto).
/// </summary>
public sealed record PeriodoCorte(int Anio, int Mes, DateOnly Desde, DateOnly Hasta)
{
    public const int DiaCorteMinimo = 1;
    public const int DiaCorteMaximo = 31;

    public static PeriodoCorte Crear(int anio, int mes, int diaCorte)
    {
        ValidarDiaCorte(diaCorte);

        var mesAnterior = new DateOnly(anio, mes, 1).AddMonths(-1);
        var desde = FechaCorte(mesAnterior.Year, mesAnterior.Month, diaCorte).AddDays(1);

        return new PeriodoCorte(anio, mes, desde, FechaCorte(anio, mes, diaCorte));
    }

    public static PeriodoCorte QueContiene(DateOnly fecha, int diaCorte)
    {
        ValidarDiaCorte(diaCorte);

        var corteDelMes = FechaCorte(fecha.Year, fecha.Month, diaCorte);
        var referencia = fecha <= corteDelMes ? fecha : fecha.AddMonths(1);

        return Crear(referencia.Year, referencia.Month, diaCorte);
    }

    public static DateOnly FechaCorte(int anio, int mes, int diaCorte) =>
        new(anio, mes, Math.Min(diaCorte, DateTime.DaysInMonth(anio, mes)));

    public bool Contiene(DateOnly fecha) => fecha >= Desde && fecha <= Hasta;

    private static void ValidarDiaCorte(int diaCorte)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(diaCorte, DiaCorteMinimo);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(diaCorte, DiaCorteMaximo);
    }
}
