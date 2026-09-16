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
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Identidad.Features.Admin.Users;

/// <summary>Nueva contraseña temporal definida por el administrador. Nunca se devuelve, registra ni audita.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ResetPasswordRequest(string NewPassword);

internal sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordValidator() => RuleFor(x => x.NewPassword).ValidNewPassword();
}

/// <summary>
/// Restablece la contraseña con el flujo oficial de Identity (token de un solo uso generado y consumido en el servidor).
/// Además desbloquea la cuenta y, al renovarse el security stamp, invalida sus sesiones abiertas.
/// </summary>
internal sealed class ResetPasswordHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ICurrentUser currentUser,
    IdentidadDbContext db,
    AuditService audit) : IHandler
{
    public async Task<Result> HandleAsync(Guid id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var restablecida = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!restablecida.Succeeded)
        {
            return UserErrors.FromIdentity(restablecida);
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);

        audit.Record(AuditActions.UserPasswordReset, user.Id, metadata: new Dictionary<string, string?>
        {
            ["lockoutCleared"] = "true",
            ["sessionsRevoked"] = "true"
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        if (currentUser.UserId == user.Id)
        {
            await signInManager.RefrescarSesionAsync(user, currentUser);
        }

        return Result.Success();
    }
}

internal static class ResetPasswordEndpoint
{
    public static void MapResetPassword(this IEndpointRouteBuilder users) =>
        users.MapPost("/{id:guid}/reset-password", async (Guid id, ResetPasswordRequest request, ResetPasswordHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToNoContent())
            .WithRequestValidation<ResetPasswordRequest>();
}
