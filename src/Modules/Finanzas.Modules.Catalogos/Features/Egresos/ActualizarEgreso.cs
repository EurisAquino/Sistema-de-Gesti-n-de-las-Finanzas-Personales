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

internal sealed class ActualizarEgresoHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<Result<EgresoResponse>> HandleAsync(int id, GuardarEgresoRequest request, CancellationToken cancellationToken)
    {
        var egreso = await (await acceso.VisiblesAsync(db.Egresos, cancellationToken)).FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (egreso is null)
        {
            return EgresoQueries.NoEncontrado(id);
        }

        if (await acceso.ValidarModificacionAsync(egreso, cancellationToken) is { } errorAcceso)
        {
            return errorAcceso;
        }

        // Aunque edite un administrador, las referencias deben ser visibles para el usuario propietario del egreso.
        var errorReferencias = await db.ValidarReferenciasAsync(request, egreso, egreso.PropietarioUsuarioId, cancellationToken);
        if (errorReferencias is not null)
        {
            return errorReferencias;
        }

        var descripcion = request.Descripcion.Trim();
        if (await db.Egresos.VisiblesPara(egreso.PropietarioUsuarioId).AnyAsync(e => e.Descripcion == descripcion && e.Id != id, cancellationToken))
        {
            return EgresoQueries.Duplicado(descripcion);
        }

        egreso.Actualizar(request.TipoEgresoId, request.RenglonEgresoId, request.TipoPagoDefectoId, descripcion);
        await db.SaveChangesAsync(cancellationToken);

        var actualizado = await db.Egresos.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(EgresoQueries.Proyeccion)
            .FirstAsync(cancellationToken);

        return await acceso.CompletarUnoAsync(actualizado, cancellationToken);
    }
}

internal static class ActualizarEgresoEndpoint
{
    public static void MapActualizarEgreso(this IEndpointRouteBuilder egresos) =>
        egresos.MapPut("/{id:int}", async (int id, GuardarEgresoRequest request, ActualizarEgresoHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<GuardarEgresoRequest>()
            .ProducesProblem(StatusCodes.Status403Forbidden);
}
