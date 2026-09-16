using System.Globalization;
using Finanzas.Modules.Identidad.Contracts;
using Finanzas.Modules.Identidad.Domain;
using Finanzas.Modules.Identidad.Infrastructure.Audit;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Identidad.Infrastructure;

internal sealed class CuentasApi(
    IdentidadDbContext db,
    AuditService audit,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ICurrentUser currentUser) : ICuentasApi
{
    public Task<CuentaInfo?> ObtenerAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new CuentaInfo(u.Id, u.UserName ?? string.Empty, u.IsActive))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, CuentaInfo>> ObtenerVariasAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, CuentaInfo>();
        }

        return await db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new CuentaInfo(u.Id, u.UserName ?? string.Empty, u.IsActive))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
    }

    public async Task RegistrarCambioUsuarioFinancieroAsync(
        Guid cuentaId, int? usuarioAnteriorId, int? usuarioNuevoId, CancellationToken cancellationToken)
    {
        audit.Record(AuditActions.UserFinanceLinkChanged, cuentaId,
            new Dictionary<string, string?> { ["usuarioFinancieroId"] = usuarioAnteriorId?.ToString(CultureInfo.InvariantCulture) },
            new Dictionary<string, string?> { ["usuarioFinancieroId"] = usuarioNuevoId?.ToString(CultureInfo.InvariantCulture) });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task EstablecerUsuarioFinancieroDeSesionAsync(int usuarioId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);

        var user = await userManager.FindByIdAsync(currentUser.UserId.ToString())
            ?? throw new InvalidOperationException("La cuenta de la sesión no existe.");

        await signInManager.IniciarConUsuarioFinancieroAsync(user, usuarioId);
    }
}
