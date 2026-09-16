using System.Data;
using Finanzas.Modules.Identidad.Domain;
using Finanzas.Modules.Identidad.Features.Shared;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.Modules.Identidad.Infrastructure.Audit;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Identidad.Features.Admin.Users;

/// <summary>Activación y desactivación. Desactivar conserva historial, relaciones y auditoría, a diferencia de eliminar.</summary>
internal sealed class ChangeUserStatusHandler(
    UserManager<ApplicationUser> userManager,
    ICurrentUser currentUser,
    IdentidadDbContext db,
    AuditService audit) : IHandler
{
    public async Task<Result> ActivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        if (user.IsActive)
        {
            return Result.Success();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        user.IsActive = true;
        if (await userManager.UpdateAsync(user) is { Succeeded: false } error)
        {
            return UserErrors.FromIdentity(error);
        }

        audit.Record(AuditActions.UserActivated, user.Id, EstadoAuditado(false), EstadoAuditado(true));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var contexto = await userManager.AdminOperationContextAsync(db, currentUser.UserId, user, cancellationToken);
        if (AdminProtection.CanDeactivate(contexto) is { } errorProteccion)
        {
            return errorProteccion;
        }

        if (!user.IsActive)
        {
            return Result.Success();
        }

        user.IsActive = false;

        // Renovar el security stamp guarda el cambio y hace que las cookies emitidas antes dejen de validarse.
        if (await userManager.UpdateSecurityStampAsync(user) is { Succeeded: false } error)
        {
            return UserErrors.FromIdentity(error);
        }

        audit.Record(AuditActions.UserDeactivated, user.Id, EstadoAuditado(true), EstadoAuditado(false),
            new Dictionary<string, string?> { ["sessionsRevoked"] = "true" });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    private static Dictionary<string, string?> EstadoAuditado(bool activo) => new() { ["isActive"] = activo ? "true" : "false" };
}

internal static class ChangeUserStatusEndpoints
{
    public static void MapChangeUserStatus(this IEndpointRouteBuilder users)
    {
        users.MapPatch("/{id:guid}/activate", async (Guid id, ChangeUserStatusHandler handler, CancellationToken ct) =>
            (await handler.ActivateAsync(id, ct)).ToNoContent());

        users.MapPatch("/{id:guid}/deactivate", async (Guid id, ChangeUserStatusHandler handler, CancellationToken ct) =>
                (await handler.DeactivateAsync(id, ct)).ToNoContent())
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
