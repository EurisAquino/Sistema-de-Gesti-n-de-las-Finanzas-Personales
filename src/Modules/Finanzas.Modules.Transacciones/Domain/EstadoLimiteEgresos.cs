using Finanzas.SharedKernel.Periodos;

namespace Finanzas.Modules.Transacciones.Domain;

public enum NivelLimite
{
    SinLimite,
    Normal,
    Alerta,
    Excedido
}

/// <summary>Consumo de egresos del usuario frente a su límite en un período de corte.</summary>
public sealed record EstadoLimiteEgresos(
    decimal Limite,
    decimal TotalEgresos,
    decimal Disponible,
    decimal PorcentajeUtilizado,
    NivelLimite Nivel,
    DateOnly PeriodoDesde,
    DateOnly PeriodoHasta)
{
    public const decimal PorcentajeAlerta = 80m;

    public static EstadoLimiteEgresos Calcular(decimal limite, decimal totalEgresos, PeriodoCorte periodo)
    {
        if (limite <= 0)
        {
            return new EstadoLimiteEgresos(0, totalEgresos, 0, 0, NivelLimite.SinLimite, periodo.Desde, periodo.Hasta);
        }

        var porcentaje = Math.Round(totalEgresos / limite * 100, 2);
        var nivel = totalEgresos > limite
            ? NivelLimite.Excedido
            : porcentaje >= PorcentajeAlerta ? NivelLimite.Alerta : NivelLimite.Normal;

        return new EstadoLimiteEgresos(limite, totalEgresos, limite - totalEgresos, porcentaje, nivel, periodo.Desde, periodo.Hasta);
    }
}
