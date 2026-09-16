using System.Text.Json.Serialization;
using FluentValidation;
using Finanzas.Modules.Identidad.Domain;
using Finanzas.Modules.Identidad.Features.Shared;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.Modules.Identidad.Infrastructure.Audit;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Time;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Identidad.Features.Admin.Users;

/// <summary>Solo datos de perfil. Credenciales, rol, estado y contraseña tienen sus propios endpoints.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateUserProfileRequest(string FirstName, string LastName, string? Phone = null);

internal sealed class UpdateUserProfileValidator : AbstractValidator<UpdateUserProfileRequest>
{
    public UpdateUserProfileValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.FirstName).ValidFirstName();
        RuleFor(x => x.LastName).ValidLastName();
        RuleFor(x => x.Phone).ValidPhone();
    }
}

internal sealed class UpdateUserProfileHandler(IdentidadDbContext db, AuditService audit, TimeProvider clock) : IHandler
{
    public async Task<Result<UserResponse>> HandleAsync(Guid id, UpdateUserProfileRequest request, CancellationToken cancellationToken)
    {
        var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == id, cancellationToken);
        if (profile is null)
        {
            return UserErrors.NotFound;
        }

        var anterior = Snapshot(profile);
        profile.Update(request.FirstName, request.LastName, request.Phone, clock.AhoraUtc());
        var nuevo = Snapshot(profile);

        if (!anterior.SequenceEqual(nuevo))
        {
            audit.Record(AuditActions.UserUpdated, id, anterior, nuevo);
        }

        await db.SaveChangesAsync(cancellationToken);
        return (await db.GetUserResponseAsync(id, clock, cancellationToken))!;
    }

    private static Dictionary<string, string?> Snapshot(UserProfile profile) => new()
    {
        ["firstName"] = profile.FirstName,
        ["lastName"] = profile.LastName,
        ["phone"] = profile.Phone
    };
}

internal static class UpdateUserProfileEndpoint
{
    public static void MapUpdateUserProfile(this IEndpointRouteBuilder users) =>
        users.MapPut("/{id:guid}", async (Guid id, UpdateUserProfileRequest request, UpdateUserProfileHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<UpdateUserProfileRequest>();
}
