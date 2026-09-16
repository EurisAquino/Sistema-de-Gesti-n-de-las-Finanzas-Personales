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

/// <summary>
/// Eliminación física, disponible solo para casos excepcionales: la acción administrativa habitual es desactivar.
/// La auditoría se conserva porque no tiene clave foránea hacia la cuenta.
/// </summary>
internal sealed class DeleteUserHandler(
    UserManager<ApplicationUser> userManager,
    ICurrentUser currentUser,
    IdentidadDbContext db,
    AuditService audit) : IHandler
{
    public async Task<Result> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var contexto = await userManager.AdminOperationContextAsync(db, currentUser.UserId, user, cancellationToken);
        if (AdminProtection.CanDelete(contexto) is { } errorProteccion)
        {
            return errorProteccion;
        }

        audit.Record(AuditActions.UserDeleted, user.Id,
            oldValue: new Dictionary<string, string?> { ["userName"] = user.UserName, ["email"] = user.Email });

        // Identity elimina la cuenta; el perfil y los roles se eliminan en cascada.
        if (await userManager.DeleteAsync(user) is { Succeeded: false } error)
        {
            return UserErrors.FromIdentity(error);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}

internal static class DeleteUserEndpoint
{
    public static void MapDeleteUser(this IEndpointRouteBuilder users) =>
        users.MapDelete("/{id:guid}", async (Guid id, DeleteUserHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, ct)).ToNoContent())
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
}
