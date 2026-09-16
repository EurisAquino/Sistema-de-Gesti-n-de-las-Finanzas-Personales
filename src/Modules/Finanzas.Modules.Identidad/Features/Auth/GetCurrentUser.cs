using Finanzas.Modules.Identidad.Features.Shared;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Identidad.Features.Auth;

/// <summary>Sesión del usuario autenticado: lo mínimo que el frontend necesita para navegar.</summary>
public sealed record CurrentUserResponse(
    Guid Id,
    string UserName,
    string Email,
    string FirstName,
    string LastName,
    IReadOnlyList<string> Roles);

internal sealed class GetCurrentUserHandler(ICurrentUser currentUser, IdentidadDbContext db) : IHandler
{
    public async Task<Result<CurrentUserResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var session = await db.GetSessionAsync(currentUser.UserId, cancellationToken);
        return session is null ? AuthErrors.InvalidSession : session;
    }
}

internal static class SessionQueries
{
    /// <summary>Devuelve la sesión de una cuenta activa, o <c>null</c> si no existe o está desactivada.</summary>
    public static async Task<CurrentUserResponse?> GetSessionAsync(this IdentidadDbContext db, Guid userId, CancellationToken cancellationToken)
    {
        var fila = await db.UsersWithProfile()
            .Where(x => x.User.Id == userId && x.User.IsActive)
            .Select(x => new { x.User.Id, x.User.UserName, x.User.Email, x.Profile.FirstName, x.Profile.LastName })
            .FirstOrDefaultAsync(cancellationToken);

        if (fila is null)
        {
            return null;
        }

        var roles = await db.RoleNamesByUserAsync([userId], cancellationToken);
        return new CurrentUserResponse(
            fila.Id,
            fila.UserName ?? string.Empty,
            fila.Email ?? string.Empty,
            fila.FirstName,
            fila.LastName,
            roles.GetValueOrDefault(userId) ?? []);
    }
}

internal static class AuthErrors
{
    /// <summary>Mensaje único para cualquier fallo de login: no revela si la cuenta existe, está bloqueada o desactivada.</summary>
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "auth.credenciales_invalidas", "Usuario o contraseña incorrectos, o la cuenta no está disponible.");

    public static readonly Error InvalidSession = Error.Unauthorized(
        "auth.sesion_invalida", "La sesión no es válida. Inicie sesión nuevamente.");
}

internal static class GetCurrentUserEndpoint
{
    public static void MapGetCurrentUser(this IEndpointRouteBuilder auth) =>
        auth.MapGet("/me", async (GetCurrentUserHandler handler, CancellationToken ct) => (await handler.HandleAsync(ct)).ToOk())
            .RequireAuthorization();
}
