using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Periodos;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Time;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

public sealed record ConsultarLimiteEgresosRequest(int UsuarioId, DateOnly? Fecha);

/// <summary>Calcula cuánto ha gastado el usuario en el período de corte que contiene la fecha indicada.</summary>
internal sealed class LimiteEgresosService(TransaccionesDbContext db)
{
    public async Task<EstadoLimiteEgresos> EvaluarAsync(UsuarioInfo usuario, DateOnly fecha, CancellationToken cancellationToken)
    {
        var periodo = PeriodoCorte.QueContiene(fecha, usuario.DiaCorte);

        var totales = await db.Transacciones.AsNoTracking()
            .Where(t => t.UsuarioId == usuario.Id
                && t.Tipo == TipoTransaccion.Egreso
                && t.FechaTransaccion >= periodo.Desde
                && t.FechaTransaccion <= periodo.Hasta)
            .CalcularTotalesAsync(cancellationToken);

        return EstadoLimiteEgresos.Calcular(usuario.LimiteEgresos, totales.TotalEgresos, periodo);
    }
}

internal sealed class ConsultarLimiteEgresosHandler(IUsuariosApi usuarios, LimiteEgresosService limites, TimeProvider clock) : IHandler
{
    public async Task<Result<EstadoLimiteEgresos>> HandleAsync(ConsultarLimiteEgresosRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerAsync(request.UsuarioId, cancellationToken);
        if (usuario is null)
        {
            return TransaccionesErrors.UsuarioNoEncontrado(request.UsuarioId);
        }

        return await limites.EvaluarAsync(usuario, request.Fecha ?? clock.Hoy(), cancellationToken);
    }
}

internal static class ConsultarLimiteEgresosEndpoint
{
    public static void MapConsultarLimiteEgresos(this IEndpointRouteBuilder transacciones) =>
        transacciones.MapGet("/limite-egresos", async ([AsParameters] ConsultarLimiteEgresosRequest request, ConsultarLimiteEgresosHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(request, ct)).ToOk());
}
