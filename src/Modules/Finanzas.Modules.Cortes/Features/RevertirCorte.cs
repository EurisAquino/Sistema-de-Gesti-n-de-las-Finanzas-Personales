using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Cortes.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Cortes.Features;

/// <summary>Elimina el último corte del usuario para reabrir su período (por ejemplo, para corregir una transacción).</summary>
internal sealed class RevertirCorteHandler(CortesDbContext db) : IHandler
{
    public async Task<Result> HandleAsync(int id, CancellationToken cancellationToken)
    {
        var corte = await db.Cortes.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (corte is null)
        {
            return CortesErrors.NoEncontrado(id);
        }

        var tieneCortePosterior = await db.Cortes.AnyAsync(
            c => c.UsuarioId == corte.UsuarioId && c.FechaCorte > corte.FechaCorte, cancellationToken);
        if (tieneCortePosterior)
        {
            return CortesErrors.NoEsUltimoCorte();
        }

        db.Cortes.Remove(corte);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

internal static class RevertirCorteEndpoint
{
    public static void MapRevertirCorte(this IEndpointRouteBuilder cortes) =>
        cortes.MapDelete("/{id:int}", async (int id, RevertirCorteHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(id, ct)).ToNoContent());
}
