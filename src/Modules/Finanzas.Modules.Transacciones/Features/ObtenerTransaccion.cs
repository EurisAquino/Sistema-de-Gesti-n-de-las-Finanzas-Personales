using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

internal sealed class ObtenerTransaccionHandler(TransaccionesDbContext db, TransaccionEnriquecedor enriquecedor) : IHandler
{
    public async Task<Result<TransaccionResponse>> HandleAsync(int id, CancellationToken cancellationToken)
    {
        var transaccion = await db.Transacciones.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (transaccion is null)
        {
            return TransaccionesErrors.NoEncontrada(id);
        }

        var detalle = await enriquecedor.EnriquecerAsync([transaccion], cancellationToken);
        return detalle[0];
    }
}

internal static class ObtenerTransaccionEndpoint
{
    public static void MapObtenerTransaccion(this IEndpointRouteBuilder transacciones) =>
        transacciones.MapGet("/{id:int}", async (int id, ObtenerTransaccionHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(id, ct)).ToOk());
}
