namespace Finanzas.Modules.Transacciones.Contracts;

public enum EstadoTransaccion
{
    Activa = 1,
    Anulada = 2
}

public sealed record TotalesPeriodo(decimal TotalIngresos, decimal TotalEgresos)
{
    public decimal Balance => TotalIngresos - TotalEgresos;
}

/// <summary>API pública del módulo de transacciones para el resto de los módulos.</summary>
public interface ITransaccionesApi
{
    /// <summary>Totales de transacciones activas del usuario en el rango (inclusivo). Sin <paramref name="desde"/> toma todo el historial.</summary>
    Task<TotalesPeriodo> ObtenerTotalesAsync(int usuarioId, DateOnly? desde, DateOnly hasta, CancellationToken cancellationToken);
}

/// <summary>
/// Puerto que el módulo de transacciones necesita para saber hasta qué fecha está cerrado
/// el período contable de un usuario. Lo implementa el módulo de cortes (inversión de dependencias).
/// </summary>
public interface ICierrePeriodoConsulta
{
    Task<DateOnly?> ObtenerUltimaFechaCorteAsync(int usuarioId, CancellationToken cancellationToken);
}
