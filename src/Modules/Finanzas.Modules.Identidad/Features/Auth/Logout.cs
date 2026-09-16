using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Handlers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Identidad.Features.Auth;

internal sealed class LogoutHandler(SignInManager<ApplicationUser> signInManager) : IHandler
{
    public Task HandleAsync() => signInManager.SignOutAsync();
}

internal static class LogoutEndpoint
{
    /// <summary>Idempotente: cerrar una sesión ya expirada también responde 204.</summary>
    public static void MapLogout(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/logout", async (LogoutHandler handler) =>
            {
                await handler.HandleAsync();
                return TypedResults.NoContent();
            })
            .AllowAnonymous();
}
