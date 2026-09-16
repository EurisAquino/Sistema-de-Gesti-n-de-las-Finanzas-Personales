using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Features.Shared;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Infrastructure;

internal sealed class TransaccionesApi(TransaccionesDbContext db) : ITransaccionesApi
{
    public Task<TotalesPeriodo> ObtenerTotalesAsync(int usuarioId, DateOnly? desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        var query = db.Transacciones.AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && t.FechaTransaccion <= hasta);

        if (desde is { } fechaDesde)
        {
            query = query.Where(t => t.FechaTransaccion >= fechaDesde);
        }

        return query.CalcularTotalesAsync(cancellationToken);
    }
}
