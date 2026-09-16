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

internal sealed class CambiarEstadoIngresoHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<Result> HandleAsync(int id, bool activo, CancellationToken cancellationToken)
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

        ingreso.CambiarEstado(activo);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

internal static class CambiarEstadoIngresoEndpoint
{
    public static void MapCambiarEstadoIngreso(this IEndpointRouteBuilder ingresos) =>
        ingresos.MapPatch("/{id:int}/estado", async (int id, CambiarEstadoRequest request, CambiarEstadoIngresoHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request.Activo, ct)).ToNoContent())
            .ProducesProblem(StatusCodes.Status403Forbidden);
}
