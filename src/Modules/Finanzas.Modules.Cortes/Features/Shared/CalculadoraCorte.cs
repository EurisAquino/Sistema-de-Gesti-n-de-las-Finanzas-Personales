using Finanzas.Modules.Cortes.Domain;
using Finanzas.Modules.Cortes.Infrastructure;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Periodos;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Cortes.Features.Shared;

/// <summary>
/// Reglas del proceso de corte:
/// <list type="bullet">
///   <item>El período debe haber llegado a su fecha de corte.</item>
///   <item>Los cortes se procesan en orden mensual y sin duplicados.</item>
///   <item>El balance inicial es el balance del corte anterior o, en el primer corte, el neto de todo el historial previo.</item>
/// </list>
/// </summary>
internal sealed class CalculadoraCorte(CortesDbContext db, ITransaccionesApi transacciones, TimeProvider clock, ICurrentUser currentUser)
{
    public async Task<Result<CorteMensual>> CalcularAsync(UsuarioInfo usuario, int anio, int mes, CancellationToken cancellationToken)
    {
        var periodo = PeriodoCorte.Crear(anio, mes, usuario.DiaCorte);
        if (periodo.Hasta > clock.Hoy())
        {
            return CortesErrors.PeriodoNoFinalizado(anio, mes, periodo.Hasta);
        }

        if (await db.Cortes.AnyAsync(c => c.UsuarioId == usuario.Id && c.Anio == anio && c.Mes == mes, cancellationToken))
        {
            return CortesErrors.CorteExistente(usuario.Nombre, anio, mes);
        }

        var ultimo = await ObtenerUltimoCorteAsync(usuario.Id, cancellationToken);
        decimal balanceInicial;

        if (ultimo is null)
        {
            var historial = await transacciones.ObtenerTotalesAsync(usuario.Id, desde: null, periodo.Desde.AddDays(-1), cancellationToken);
            balanceInicial = historial.Balance;
        }
        else
        {
            var siguiente = ultimo.SiguientePeriodo();
            if (siguiente != (anio, mes))
            {
                return CortesErrors.FueraDeSecuencia(siguiente.Anio, siguiente.Mes);
            }

            balanceInicial = ultimo.BalanceAlCorte;
            // Si el usuario cambió su día de corte, el período continúa justo después del corte anterior.
            periodo = periodo with { Desde = ultimo.FechaCorte.AddDays(1) };
        }

        var totales = await transacciones.ObtenerTotalesAsync(usuario.Id, periodo.Desde, periodo.Hasta, cancellationToken);

        return CorteMensual.Procesar(
            usuario.Id,
            periodo,
            balanceInicial,
            totales.TotalIngresos,
            totales.TotalEgresos,
            clock.AhoraUtc(),
            currentUser.IsAuthenticated ? currentUser.UserId : null);
    }

    /// <summary>Período sugerido para el próximo corte del usuario.</summary>
    public async Task<PeriodoCorte> ProximoPeriodoAsync(UsuarioInfo usuario, CancellationToken cancellationToken)
    {
        var ultimo = await ObtenerUltimoCorteAsync(usuario.Id, cancellationToken);
        if (ultimo is not null)
        {
            var (anio, mes) = ultimo.SiguientePeriodo();
            return PeriodoCorte.Crear(anio, mes, usuario.DiaCorte) with { Desde = ultimo.FechaCorte.AddDays(1) };
        }

        var hoy = clock.Hoy();
        var actual = PeriodoCorte.QueContiene(hoy, usuario.DiaCorte);
        return actual.Hasta == hoy ? actual : PeriodoCorte.QueContiene(actual.Desde.AddDays(-1), usuario.DiaCorte);
    }

    private Task<CorteMensual?> ObtenerUltimoCorteAsync(int usuarioId, CancellationToken cancellationToken) =>
        db.Cortes.AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .OrderByDescending(c => c.FechaCorte)
            .FirstOrDefaultAsync(cancellationToken);
}
