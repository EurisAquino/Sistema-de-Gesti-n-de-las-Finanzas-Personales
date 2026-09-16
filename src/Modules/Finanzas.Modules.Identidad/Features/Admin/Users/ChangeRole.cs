using System.Data;
using System.Text.Json.Serialization;
using FluentValidation;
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

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ChangeRoleRequest(string Role);

internal sealed class ChangeRoleValidator : AbstractValidator<ChangeRoleRequest>
{
    public ChangeRoleValidator() => RuleFor(x => x.Role).ValidRole();
}

internal sealed class ChangeRoleHandler(
    UserManager<ApplicationUser> userManager,
    ICurrentUser currentUser,
    IdentidadDbContext db,
    AuditService audit,
    TimeProvider clock) : IHandler
{
    public async Task<Result<UserResponse>> HandleAsync(Guid id, ChangeRoleRequest request, CancellationToken cancellationToken)
    {
        var nuevoRol = Roles.Normalize(request.Role);
        if (nuevoRol is null || !await db.RoleExistsAsync(nuevoRol, cancellationToken))
        {
            return UserErrors.RoleNotFound(request.Role);
        }

        // Serializable: el conteo de administradores activos no puede cambiar entre la verificación y el cambio.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var rolesActuales = await userManager.GetRolesAsync(user);
        if (rolesActuales.Count == 1 && rolesActuales[0] == nuevoRol)
        {
            return (await db.GetUserResponseAsync(user.Id, clock, cancellationToken))!;
        }

        var contexto = await userManager.AdminOperationContextAsync(db, currentUser.UserId, user, cancellationToken);
        if (AdminProtection.CanChangeRole(contexto, nuevoRol) is { } error)
        {
            return error;
        }

        if (rolesActuales.Count > 0 && await userManager.RemoveFromRolesAsync(user, rolesActuales) is { Succeeded: false } errorQuitar)
        {
            return UserErrors.FromIdentity(errorQuitar);
        }

        if (await userManager.AddToRoleAsync(user, nuevoRol) is { Succeeded: false } errorAgregar)
        {
            return UserErrors.FromIdentity(errorAgregar);
        }

        // Los roles viajan como claims en la cookie: se renueva el security stamp para invalidar las sesiones anteriores.
        await userManager.UpdateSecurityStampAsync(user);

        audit.Record(AuditActions.UserRoleChanged, user.Id,
            new Dictionary<string, string?> { ["role"] = string.Join(",", rolesActuales) },
            new Dictionary<string, string?> { ["role"] = nuevoRol });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return (await db.GetUserResponseAsync(user.Id, clock, cancellationToken))!;
    }
}

internal static class ChangeRoleEndpoint
{
    public static void MapChangeRole(this IEndpointRouteBuilder users) =>
        users.MapPatch("/{id:guid}/role", async (Guid id, ChangeRoleRequest request, ChangeRoleHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<ChangeRoleRequest>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
}
