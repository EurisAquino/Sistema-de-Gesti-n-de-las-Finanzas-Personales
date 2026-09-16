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

namespace Finanzas.Modules.Identidad.Features.Admin.Users;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateCredentialsRequest(string Email, string UserName);

internal sealed class UpdateCredentialsValidator : AbstractValidator<UpdateCredentialsRequest>
{
    public UpdateCredentialsValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.UserName).ValidUserName();
    }
}

/// <summary>
/// Cambia correo y nombre de usuario con las APIs de Identity, que renuevan el security stamp:
/// las sesiones abiertas de la cuenta dejan de ser válidas.
/// </summary>
internal sealed class UpdateCredentialsHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ICurrentUser currentUser,
    IdentidadDbContext db,
    AuditService audit,
    TimeProvider clock) : IHandler
{
    public async Task<Result<UserResponse>> HandleAsync(Guid id, UpdateCredentialsRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var email = request.Email.Trim();
        var userName = request.UserName.Trim();
        var cambiaEmail = !string.Equals(email, user.Email, StringComparison.Ordinal);
        var cambiaUserName = !string.Equals(userName, user.UserName, StringComparison.Ordinal);

        if (cambiaEmail && await userManager.FindByEmailAsync(email) is { } otroEmail && otroEmail.Id != user.Id)
        {
            return UserErrors.DuplicateEmail;
        }

        if (cambiaUserName && await userManager.FindByNameAsync(userName) is { } otroNombre && otroNombre.Id != user.Id)
        {
            return UserErrors.DuplicateUserName;
        }

        if (cambiaEmail || cambiaUserName)
        {
            var anterior = new Dictionary<string, string?> { ["email"] = user.Email, ["userName"] = user.UserName };

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            if (cambiaEmail && await userManager.SetEmailAsync(user, email) is { Succeeded: false } errorEmail)
            {
                return UserErrors.FromIdentity(errorEmail);
            }

            if (cambiaUserName && await userManager.SetUserNameAsync(user, userName) is { Succeeded: false } errorNombre)
            {
                return UserErrors.FromIdentity(errorNombre);
            }

            audit.Record(AuditActions.UserCredentialsUpdated, user.Id, anterior,
                new Dictionary<string, string?> { ["email"] = user.Email, ["userName"] = user.UserName });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            if (currentUser.UserId == user.Id)
            {
                // El administrador cambió sus propias credenciales: se reemite su cookie con el nuevo security stamp.
                await signInManager.RefrescarSesionAsync(user, currentUser);
            }
        }

        return (await db.GetUserResponseAsync(user.Id, clock, cancellationToken))!;
    }
}

internal static class UpdateCredentialsEndpoint
{
    public static void MapUpdateCredentials(this IEndpointRouteBuilder users) =>
        users.MapPatch("/{id:guid}/credentials", async (Guid id, UpdateCredentialsRequest request, UpdateCredentialsHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<UpdateCredentialsRequest>()
            .ProducesProblem(StatusCodes.Status409Conflict);
}
