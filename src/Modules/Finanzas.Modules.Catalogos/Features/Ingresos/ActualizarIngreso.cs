using Finanzas.Modules.Catalogos.Domain;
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

internal sealed class ActualizarIngresoHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<Result<IngresoResponse>> HandleAsync(int id, GuardarIngresoRequest request, CancellationToken cancellationToken)
    {
        var ingreso = await (await acceso.VisiblesAsync(db.Ingresos, cancellationToken)).FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (ingreso is null)
        {
            return IngresoQueries.NoEncontrado(id);
        }

        if (await acceso.ValidarModificacionAsync(ingreso, cancellationToken) is { } errorAcceso)
        {
            return errorAcceso;
        }

        var errorReferencia = await db.ValidarReferenciaAsync<TipoIngreso>(
            request.TipoIngresoId, ingreso.TipoIngresoId, ingreso.PropietarioUsuarioId, cancellationToken);
        if (errorReferencia is not null)
        {
            return errorReferencia;
        }

        var descripcion = request.Descripcion.Trim();
        if (await db.Ingresos.VisiblesPara(ingreso.PropietarioUsuarioId).AnyAsync(i => i.Descripcion == descripcion && i.Id != id, cancellationToken))
        {
            return IngresoQueries.Duplicado(descripcion);
        }

        ingreso.Actualizar(request.TipoIngresoId, descripcion, request.Institucion);
        await db.SaveChangesAsync(cancellationToken);

        var actualizado = await db.Ingresos.AsNoTracking()
            .Where(i => i.Id == id)
            .Select(IngresoQueries.Proyeccion)
            .FirstAsync(cancellationToken);

        return await acceso.CompletarUnoAsync(actualizado, cancellationToken);
    }
}

internal static class ActualizarIngresoEndpoint
{
    public static void MapActualizarIngreso(this IEndpointRouteBuilder ingresos) =>
        ingresos.MapPut("/{id:int}", async (int id, GuardarIngresoRequest request, ActualizarIngresoHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<GuardarIngresoRequest>()
            .ProducesProblem(StatusCodes.Status403Forbidden);
}
