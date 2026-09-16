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

internal sealed class CambiarEstadoEgresoHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<Result> HandleAsync(int id, bool activo, CancellationToken cancellationToken)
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

        egreso.CambiarEstado(activo);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

internal static class CambiarEstadoEgresoEndpoint
{
    public static void MapCambiarEstadoEgreso(this IEndpointRouteBuilder egresos) =>
        egresos.MapPatch("/{id:int}/estado", async (int id, CambiarEstadoRequest request, CambiarEstadoEgresoHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request.Activo, ct)).ToNoContent())
            .ProducesProblem(StatusCodes.Status403Forbidden);
}
