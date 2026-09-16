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
using Finanzas.SharedKernel.Time;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Identidad.Features.Admin.Users;

/// <summary>Campos desconocidos (p. ej. passwordHash, isAdmin) hacen fallar la solicitud en lugar de ignorarse.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateUserRequest(
    string FirstName,
    string LastName,
    string Email,
    string UserName,
    string Password,
    string Role,
    string? Phone = null);

internal sealed class CreateUserValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.FirstName).ValidFirstName();
        RuleFor(x => x.LastName).ValidLastName();
        RuleFor(x => x.Phone).ValidPhone();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.UserName).ValidUserName();
        RuleFor(x => x.Password).ValidNewPassword();
        RuleFor(x => x.Role).ValidRole();
    }
}

internal sealed class CreateUserHandler(
    UserManager<ApplicationUser> userManager,
    IdentidadDbContext db,
    AuditService audit,
    TimeProvider clock) : IHandler
{
    public async Task<Result<UserResponse>> HandleAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var role = Roles.Normalize(request.Role);
        if (role is null || !await db.RoleExistsAsync(role, cancellationToken))
        {
            return UserErrors.RoleNotFound(request.Role);
        }

        if (await userManager.FindByEmailAsync(request.Email.Trim()) is not null)
        {
            return UserErrors.DuplicateEmail;
        }

        if (await userManager.FindByNameAsync(request.UserName.Trim()) is not null)
        {
            return UserErrors.DuplicateUserName;
        }

        var now = clock.AhoraUtc();

        // Cuenta, rol, perfil y auditoría se confirman juntos: si algo falla no quedan datos parciales.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var user = ApplicationUser.Create(request.UserName, request.Email, now);
        var creado = await userManager.CreateAsync(user, request.Password);
        if (!creado.Succeeded)
        {
            return UserErrors.FromIdentity(creado);
        }

        var rolAsignado = await userManager.AddToRoleAsync(user, role);
        if (!rolAsignado.Succeeded)
        {
            return UserErrors.FromIdentity(rolAsignado);
        }

        var profile = UserProfile.Create(user.Id, request.FirstName, request.LastName, request.Phone, now);
        db.UserProfiles.Add(profile);
        audit.Record(AuditActions.UserCreated, user.Id, newValue: new Dictionary<string, string?>
        {
            ["userName"] = user.UserName,
            ["email"] = user.Email,
            ["role"] = role,
            ["firstName"] = profile.FirstName,
            ["lastName"] = profile.LastName
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return (await db.GetUserResponseAsync(user.Id, clock, cancellationToken))!;
    }
}

internal static class CreateUserEndpoint
{
    public static void MapCreateUser(this IEndpointRouteBuilder users) =>
        users.MapPost("/", async (CreateUserRequest request, HttpContext http, CreateUserHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreated(http, u => u.Id))
            .WithRequestValidation<CreateUserRequest>()
            .ProducesProblem(StatusCodes.Status409Conflict);
}
