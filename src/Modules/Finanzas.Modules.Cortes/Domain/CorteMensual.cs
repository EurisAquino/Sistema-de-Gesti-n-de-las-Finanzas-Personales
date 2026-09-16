using Finanzas.SharedKernel.Periodos;

namespace Finanzas.Modules.Cortes.Domain;

/// <summary>Cierre contable mensual de un usuario. Una vez procesado, el período queda bloqueado para cambios.</summary>
internal sealed class CorteMensual
{
    private CorteMensual()
    {
    }

    public int Id { get; private set; }

    public int UsuarioId { get; private set; }

    public int Anio { get; private set; }

    public int Mes { get; private set; }

    public DateOnly FechaDesde { get; private set; }

    public DateOnly FechaCorte { get; private set; }

    public decimal BalanceInicial { get; private set; }

    public decimal TotalIngresos { get; private set; }

    public decimal TotalEgresos { get; private set; }

    public decimal BalanceAlCorte { get; private set; }

    public DateTime FechaProceso { get; private set; }

    /// <summary>Cuenta que procesó el corte: el propio titular o un administrador.</summary>
    public Guid? ProcesadoPorCuentaId { get; private set; }

    public static CorteMensual Procesar(
        int usuarioId,
        PeriodoCorte periodo,
        decimal balanceInicial,
        decimal totalIngresos,
        decimal totalEgresos,
        DateTime fechaProcesoUtc,
        Guid? procesadoPorCuentaId = null)
    {
        if (procesadoPorCuentaId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de la cuenta no es válido.", nameof(procesadoPorCuentaId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        ArgumentOutOfRangeException.ThrowIfNegative(totalIngresos);
        ArgumentOutOfRangeException.ThrowIfNegative(totalEgresos);
        if (periodo.Desde > periodo.Hasta)
        {
            throw new ArgumentException("La fecha inicial del período no puede ser posterior a la fecha de corte.", nameof(periodo));
        }

        return new CorteMensual
        {
            UsuarioId = usuarioId,
            Anio = periodo.Anio,
            Mes = periodo.Mes,
            FechaDesde = periodo.Desde,
            FechaCorte = periodo.Hasta,
            BalanceInicial = balanceInicial,
            TotalIngresos = totalIngresos,
            TotalEgresos = totalEgresos,
            BalanceAlCorte = balanceInicial + totalIngresos - totalEgresos,
            FechaProceso = fechaProcesoUtc,
            ProcesadoPorCuentaId = procesadoPorCuentaId
        };
    }

    public (int Anio, int Mes) SiguientePeriodo()
    {
        var siguiente = new DateOnly(Anio, Mes, 1).AddMonths(1);
        return (siguiente.Year, siguiente.Month);
    }
}
