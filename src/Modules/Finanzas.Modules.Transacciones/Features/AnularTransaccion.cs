using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

internal sealed class AnularTransaccionHandler(TransaccionesDbContext db, ICierrePeriodoConsulta cierres) : IHandler
{
    public async Task<Result> HandleAsync(int id, CancellationToken cancellationToken)
    {
        var transaccion = await db.Transacciones.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (transaccion is null)
        {
            return TransaccionesErrors.NoEncontrada(id);
        }

        var errorPeriodo = await cierres.ValidarPeriodoAbiertoAsync(transaccion.UsuarioId, transaccion.FechaTransaccion, cancellationToken);
        if (errorPeriodo is not null)
        {
            return errorPeriodo;
        }

        var resultado = transaccion.Anular();
        if (!resultado.IsSuccess)
        {
            return resultado;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

internal static class AnularTransaccionEndpoint
{
    public static void MapAnularTransaccion(this IEndpointRouteBuilder transacciones) =>
        transacciones.MapPatch("/{id:int}/anular", async (int id, AnularTransaccionHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(id, ct)).ToNoContent());
}
