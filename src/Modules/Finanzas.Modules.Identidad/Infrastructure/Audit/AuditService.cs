using Finanzas.Modules.Identidad.Domain;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Time;

namespace Finanzas.Modules.Identidad.Infrastructure.Audit;

/// <summary>
/// Agrega registros de auditoría al DbContext del caso de uso: se guardan en la misma transacción que el cambio auditado.
/// El actor sale siempre de la identidad autenticada.
/// </summary>
internal sealed class AuditService(IdentidadDbContext db, ICurrentUser currentUser, TimeProvider clock)
{
    public void Record(
        string action,
        Guid targetUserId,
        IReadOnlyDictionary<string, string?>? oldValue = null,
        IReadOnlyDictionary<string, string?>? newValue = null,
        IReadOnlyDictionary<string, string?>? metadata = null) =>
        db.AuditLogs.Add(AuditLog.Create(
            action,
            currentUser.IsAuthenticated ? currentUser.UserId : null,
            targetUserId,
            clock.AhoraUtc(),
            oldValue,
            newValue,
            metadata));
}
