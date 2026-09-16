using FluentValidation;
using Finanzas.Modules.Cortes.Domain;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Cortes.Infrastructure;
using Finanzas.Modules.Identidad.Contracts;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Cortes.Features;

/// <summary>Filtros del reporte: rango sobre la fecha de corte y usuario.</summary>
public sealed record ReporteCortesRequest(int? UsuarioId, DateOnly? Desde, DateOnly? Hasta) : IRangoFechaCorte;

internal interface IRangoFechaCorte
{
    DateOnly? Desde { get; }

    DateOnly? Hasta { get; }
}

public sealed record ReporteCortesResponse(
    IReadOnlyList<CorteResponse> Cortes,
    int CantidadCortes,
    decimal TotalIngresos,
    decimal TotalEgresos,
    decimal ResultadoNeto);

internal sealed class ReporteCortesValidator : RangoFechaCorteValidator<ReporteCortesRequest>;

internal abstract class RangoFechaCorteValidator<T> : AbstractValidator<T>
    where T : IRangoFechaCorte
{
    protected RangoFechaCorteValidator() =>
        RuleFor(x => x.Hasta)
            .GreaterThanOrEqualTo(x => x.Desde).WithMessage("La fecha hasta debe ser mayor o igual a la fecha desde.")
            .When(x => x.Desde.HasValue && x.Hasta.HasValue);
}

/// <summary>
/// Reporte de cortes de todos los usuarios o de uno específico. Cada corte indica quién lo procesó
/// (el titular o un administrador), para dar contexto en los reportes generales.
/// </summary>
internal sealed class ReporteCortesHandler(CortesDbContext db, IUsuariosApi usuarios, ICuentasApi cuentas) : IHandler
{
    public async Task<ReporteCortesResponse> GenerarAsync(ReporteCortesRequest request, CancellationToken cancellationToken)
    {
        var query = db.Cortes.AsNoTracking();

        if (request.UsuarioId is { } usuarioId)
        {
            query = query.Where(c => c.UsuarioId == usuarioId);
        }

        if (request.Desde is { } desde)
        {
            query = query.Where(c => c.FechaCorte >= desde);
        }

        if (request.Hasta is { } hasta)
        {
            query = query.Where(c => c.FechaCorte <= hasta);
        }

        var cortes = await query
            .OrderByDescending(c => c.FechaCorte)
            .ThenBy(c => c.UsuarioId)
            .ToListAsync(cancellationToken);

        var respuestas = await MapearAsync(cortes, cancellationToken);
        var totalIngresos = cortes.Sum(c => c.TotalIngresos);
        var totalEgresos = cortes.Sum(c => c.TotalEgresos);

        return new ReporteCortesResponse(respuestas, cortes.Count, totalIngresos, totalEgresos, totalIngresos - totalEgresos);
    }

    public async Task<Result<CorteResponse>> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var corte = await db.Cortes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (corte is null)
        {
            return CortesErrors.NoEncontrado(id);
        }

        var respuestas = await MapearAsync([corte], cancellationToken);
        return respuestas[0];
    }

    private async Task<IReadOnlyList<CorteResponse>> MapearAsync(IReadOnlyList<CorteMensual> cortes, CancellationToken cancellationToken)
    {
        var nombres = await usuarios.ObtenerVariosAsync(cortes.Select(c => c.UsuarioId).Distinct().ToList(), cancellationToken);
        var procesadores = await cuentas.ObtenerVariasAsync(
            cortes.Select(c => c.ProcesadoPorCuentaId).OfType<Guid>().Distinct().ToList(), cancellationToken);

        return cortes
            .Select(c => c.ToResponse(
                nombres.GetValueOrDefault(c.UsuarioId)?.Nombre ?? "(no disponible)",
                c.ProcesadoPorCuentaId is { } cuentaId ? procesadores.GetValueOrDefault(cuentaId)?.UserName : null))
            .ToList();
    }
}

internal static class ReporteCortesEndpoints
{
    public static void MapReporteCortes(this IEndpointRouteBuilder cortes)
    {
        cortes.MapGet("/", async ([AsParameters] ReporteCortesRequest request, ReporteCortesHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.GenerarAsync(request, ct)))
            .WithRequestValidation<ReporteCortesRequest>();

        cortes.MapGet("/{id:int}", async (int id, ReporteCortesHandler handler, CancellationToken ct) =>
            (await handler.ObtenerAsync(id, ct)).ToOk());
    }
}
