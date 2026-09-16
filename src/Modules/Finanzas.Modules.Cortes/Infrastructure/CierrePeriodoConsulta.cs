using Finanzas.Modules.Transacciones.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Cortes.Infrastructure;

internal sealed class CierrePeriodoConsulta(CortesDbContext db) : ICierrePeriodoConsulta
{
    public Task<DateOnly?> ObtenerUltimaFechaCorteAsync(int usuarioId, CancellationToken cancellationToken) =>
        db.Cortes.AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .MaxAsync(c => (DateOnly?)c.FechaCorte, cancellationToken);
}
