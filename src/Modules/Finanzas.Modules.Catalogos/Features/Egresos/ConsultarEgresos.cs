using Finanzas.Modules.Catalogos.Features.Shared;
using Finanzas.Modules.Catalogos.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Features.Egresos;

public sealed record FiltroEgresosRequest(
    string? Buscar,
    bool? Activo,
    int? TipoEgresoId,
    int? RenglonEgresoId,
    AlcanceCatalogo? Alcance,
    Guid? PropietarioCuentaId,
    int? PropietarioUsuarioId);

internal sealed class ConsultarEgresosHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<IReadOnlyList<EgresoResponse>> ListarAsync(FiltroEgresosRequest filtro, CancellationToken cancellationToken)
    {
        var query = await acceso.FiltrarAsync(db.Egresos.AsNoTracking(), filtro.Alcance, filtro.PropietarioCuentaId, filtro.PropietarioUsuarioId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            query = query.Where(e => e.Descripcion.Contains(texto));
        }

        if (filtro.Activo is { } activo)
        {
            query = query.Where(e => e.Activo == activo);
        }

        if (filtro.TipoEgresoId is { } tipoEgresoId)
        {
            query = query.Where(e => e.TipoEgresoId == tipoEgresoId);
        }

        if (filtro.RenglonEgresoId is { } renglonId)
        {
            query = query.Where(e => e.RenglonEgresoId == renglonId);
        }

        var items = await query.OrderBy(e => e.Descripcion).Select(EgresoQueries.Proyeccion).ToListAsync(cancellationToken);
        return await acceso.CompletarAsync(items, cancellationToken);
    }

    public async Task<Result<EgresoResponse>> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var egreso = await (await acceso.VisiblesAsync(db.Egresos.AsNoTracking(), cancellationToken))
            .Where(e => e.Id == id)
            .Select(EgresoQueries.Proyeccion)
            .FirstOrDefaultAsync(cancellationToken);

        return egreso is null ? EgresoQueries.NoEncontrado(id) : await acceso.CompletarUnoAsync(egreso, cancellationToken);
    }
}

internal static class ConsultarEgresosEndpoints
{
    public static void MapConsultarEgresos(this IEndpointRouteBuilder egresos)
    {
        egresos.MapGet("/", async ([AsParameters] FiltroEgresosRequest filtro, ConsultarEgresosHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.ListarAsync(filtro, ct)));

        egresos.MapGet("/{id:int}", async (int id, ConsultarEgresosHandler handler, CancellationToken ct) =>
            (await handler.ObtenerAsync(id, ct)).ToOk());
    }
}
