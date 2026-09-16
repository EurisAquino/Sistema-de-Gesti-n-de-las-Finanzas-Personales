using Finanzas.Modules.Identidad.Features.Shared;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Identidad.Features.Admin.Users;

public sealed record UsersFilterRequest(string? Search, bool? IsActive, string? Role);

internal sealed class GetUsersHandler(IdentidadDbContext db, TimeProvider clock) : IHandler
{
    public async Task<Result<List<UserResponse>>> ListAsync(UsersFilterRequest filter, CancellationToken cancellationToken)
    {
        var query = db.UsersWithProfile();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var texto = filter.Search.Trim();
            query = query.Where(x =>
                x.User.UserName!.Contains(texto) ||
                x.User.Email!.Contains(texto) ||
                x.Profile.FirstName.Contains(texto) ||
                x.Profile.LastName.Contains(texto));
        }

        if (filter.IsActive is { } activo)
        {
            query = query.Where(x => x.User.IsActive == activo);
        }

        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var role = Roles.Normalize(filter.Role);
            if (role is null)
            {
                return UserErrors.RoleNotFound(filter.Role);
            }

            var roleNormalizado = role.ToUpperInvariant();
            query = query.Where(x => db.UserRoles.Any(ur =>
                ur.UserId == x.User.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == roleNormalizado)));
        }

        return await query
            .OrderBy(x => x.Profile.FirstName)
            .ThenBy(x => x.Profile.LastName)
            .ToResponsesAsync(db, clock, cancellationToken);
    }

    public async Task<Result<UserResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.GetUserResponseAsync(id, clock, cancellationToken) is { } user ? user : UserErrors.NotFound;
}

internal static class GetUsersEndpoints
{
    public static void MapGetUsers(this IEndpointRouteBuilder users)
    {
        users.MapGet("/", async ([AsParameters] UsersFilterRequest filter, GetUsersHandler handler, CancellationToken ct) =>
            (await handler.ListAsync(filter, ct)).ToOk());

        users.MapGet("/{id:guid}", async (Guid id, GetUsersHandler handler, CancellationToken ct) =>
                (await handler.GetByIdAsync(id, ct)).ToOk())
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
