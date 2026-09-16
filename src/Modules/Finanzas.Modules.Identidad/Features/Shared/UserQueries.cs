using Finanzas.Modules.Identidad.Domain;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Identidad.Features.Shared;

/// <summary>Representación segura de una cuenta: nunca incluye hash, security stamp ni tokens.</summary>
public sealed record UserResponse(
    Guid Id,
    string UserName,
    string Email,
    string FirstName,
    string LastName,
    string? Phone,
    string Role,
    bool IsActive,
    bool IsLockedOut,
    DateTime CreatedAt,
    DateTime UpdatedAt);

internal sealed class UserWithProfile
{
    public required ApplicationUser User { get; init; }

    public required UserProfile Profile { get; init; }
}

internal static class UserQueries
{
    private static readonly string AdminNormalizado = Roles.Admin.ToUpperInvariant();

    public static IQueryable<UserWithProfile> UsersWithProfile(this IdentidadDbContext db) =>
        from user in db.Users.AsNoTracking()
        join profile in db.UserProfiles.AsNoTracking() on user.Id equals profile.UserId
        select new UserWithProfile { User = user, Profile = profile };

    /// <summary>Proyecta solo columnas seguras y completa el rol de cada cuenta.</summary>
    public static async Task<List<UserResponse>> ToResponsesAsync(
        this IQueryable<UserWithProfile> query, IdentidadDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var filas = await query
            .Select(x => new
            {
                x.User.Id,
                x.User.UserName,
                x.User.Email,
                x.Profile.FirstName,
                x.Profile.LastName,
                x.Profile.Phone,
                x.User.IsActive,
                x.User.LockoutEnd,
                x.User.CreatedAt,
                x.Profile.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var roles = await db.RoleNamesByUserAsync(filas.Select(f => f.Id).ToList(), cancellationToken);
        var ahora = clock.GetUtcNow();

        return filas
            .Select(f => new UserResponse(
                f.Id,
                f.UserName ?? string.Empty,
                f.Email ?? string.Empty,
                f.FirstName,
                f.LastName,
                f.Phone,
                RolPrincipal(roles.GetValueOrDefault(f.Id)),
                f.IsActive,
                f.LockoutEnd > ahora,
                f.CreatedAt,
                f.UpdatedAt))
            .ToList();
    }

    public static async Task<UserResponse?> GetUserResponseAsync(
        this IdentidadDbContext db, Guid id, TimeProvider clock, CancellationToken cancellationToken) =>
        (await db.UsersWithProfile().Where(x => x.User.Id == id).ToResponsesAsync(db, clock, cancellationToken)).FirstOrDefault();

    public static async Task<Dictionary<Guid, string[]>> RoleNamesByUserAsync(
        this IdentidadDbContext db, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var asignaciones = await (
                from userRole in db.UserRoles.AsNoTracking()
                join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new { userRole.UserId, role.Name })
            .ToListAsync(cancellationToken);

        return asignaciones
            .GroupBy(a => a.UserId)
            .ToDictionary(g => g.Key, g => g.Select(a => a.Name!).Order(StringComparer.Ordinal).ToArray());
    }

    public static Task<int> CountActiveAdminsAsync(this IdentidadDbContext db, CancellationToken cancellationToken) =>
        (from userRole in db.UserRoles
         join role in db.Roles on userRole.RoleId equals role.Id
         join user in db.Users on userRole.UserId equals user.Id
         where role.NormalizedName == AdminNormalizado && user.IsActive
         select user.Id)
        .Distinct()
        .CountAsync(cancellationToken);

    public static Task<bool> RoleExistsAsync(this IdentidadDbContext db, string role, CancellationToken cancellationToken) =>
        db.Roles.AnyAsync(r => r.Name == role, cancellationToken);

    /// <summary>Reúne el estado actual necesario para aplicar <see cref="AdminProtection"/>.</summary>
    public static async Task<AdminOperationContext> AdminOperationContextAsync(
        this UserManager<ApplicationUser> userManager,
        IdentidadDbContext db,
        Guid actorUserId,
        ApplicationUser target,
        CancellationToken cancellationToken)
    {
        var esAdmin = await userManager.IsInRoleAsync(target, Roles.Admin);
        var adminsActivos = await db.CountActiveAdminsAsync(cancellationToken);
        return new AdminOperationContext(actorUserId, target.Id, esAdmin && target.IsActive, adminsActivos);
    }

    /// <summary>El diseño asigna un rol por cuenta; si hubiera varios, Admin prevalece.</summary>
    private static string RolPrincipal(string[]? roles) =>
        roles is null || roles.Length == 0 ? string.Empty
        : roles.Contains(Roles.Admin) ? Roles.Admin
        : roles[0];
}
