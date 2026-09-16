using Finanzas.Modules.Identidad.Features.Shared;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Identidad.Features.Me;

public sealed record MyProfileResponse(
    Guid Id,
    string UserName,
    string Email,
    string FirstName,
    string LastName,
    string? Phone,
    IReadOnlyList<string> Roles,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary>
/// Perfil propio. El identificador sale exclusivamente de la identidad autenticada:
/// el endpoint no acepta ningún id, así que no hay forma de pedir el perfil de otra cuenta.
/// </summary>
internal sealed class GetMyProfileHandler(ICurrentUser currentUser, IdentidadDbContext db) : IHandler
{
    private static readonly Error PerfilNoEncontrado = Error.NotFound(
        "identidad.perfil_no_encontrado", "No se encontró el perfil de la cuenta.");

    public async Task<Result<MyProfileResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var fila = await db.UsersWithProfile()
            .Where(x => x.User.Id == userId)
            .Select(x => new
            {
                x.User.UserName,
                x.User.Email,
                x.Profile.FirstName,
                x.Profile.LastName,
                x.Profile.Phone,
                x.Profile.CreatedAt,
                x.Profile.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (fila is null)
        {
            return PerfilNoEncontrado;
        }

        var roles = await db.RoleNamesByUserAsync([userId], cancellationToken);
        return new MyProfileResponse(
            userId,
            fila.UserName ?? string.Empty,
            fila.Email ?? string.Empty,
            fila.FirstName,
            fila.LastName,
            fila.Phone,
            roles.GetValueOrDefault(userId) ?? [],
            fila.CreatedAt,
            fila.UpdatedAt);
    }
}

internal static class GetMyProfileEndpoint
{
    public static void MapGetMyProfile(this IEndpointRouteBuilder me) =>
        me.MapGet("/profile", async (GetMyProfileHandler handler, CancellationToken ct) => (await handler.HandleAsync(ct)).ToOk());
}
