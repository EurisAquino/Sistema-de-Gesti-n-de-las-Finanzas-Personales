using Finanzas.Modules.Catalogos.Features.Shared;
using Finanzas.Modules.Catalogos.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Features.Ingresos;

public sealed record FiltroIngresosRequest(
    string? Buscar, bool? Activo, int? TipoIngresoId, AlcanceCatalogo? Alcance, Guid? PropietarioCuentaId, int? PropietarioUsuarioId);

internal sealed class ConsultarIngresosHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<IReadOnlyList<IngresoResponse>> ListarAsync(FiltroIngresosRequest filtro, CancellationToken cancellationToken)
    {
        var query = await acceso.FiltrarAsync(db.Ingresos.AsNoTracking(), filtro.Alcance, filtro.PropietarioCuentaId, filtro.PropietarioUsuarioId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            query = query.Where(i => i.Descripcion.Contains(texto) || i.Institucion.Contains(texto));
        }

        if (filtro.Activo is { } activo)
        {
            query = query.Where(i => i.Activo == activo);
        }

        if (filtro.TipoIngresoId is { } tipoIngresoId)
        {
            query = query.Where(i => i.TipoIngresoId == tipoIngresoId);
        }

        var items = await query.OrderBy(i => i.Descripcion).Select(IngresoQueries.Proyeccion).ToListAsync(cancellationToken);
        return await acceso.CompletarAsync(items, cancellationToken);
    }

    public async Task<Result<IngresoResponse>> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var ingreso = await (await acceso.VisiblesAsync(db.Ingresos.AsNoTracking(), cancellationToken))
            .Where(i => i.Id == id)
            .Select(IngresoQueries.Proyeccion)
            .FirstOrDefaultAsync(cancellationToken);

        return ingreso is null ? IngresoQueries.NoEncontrado(id) : await acceso.CompletarUnoAsync(ingreso, cancellationToken);
    }
}

internal static class ConsultarIngresosEndpoints
{
    public static void MapConsultarIngresos(this IEndpointRouteBuilder ingresos)
    {
        ingresos.MapGet("/", async ([AsParameters] FiltroIngresosRequest filtro, ConsultarIngresosHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.ListarAsync(filtro, ct)));

        ingresos.MapGet("/{id:int}", async (int id, ConsultarIngresosHandler handler, CancellationToken ct) =>
            (await handler.ObtenerAsync(id, ct)).ToOk());
    }
}
