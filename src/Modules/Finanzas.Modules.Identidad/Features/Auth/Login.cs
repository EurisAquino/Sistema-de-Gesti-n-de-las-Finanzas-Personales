using FluentValidation;
using Finanzas.Modules.Identidad.Features.Shared;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Finanzas.Modules.Identidad.Features.Auth;

public sealed record LoginRequest(string UserNameOrEmail, string Password);

internal sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.UserNameOrEmail)
            .NotEmpty().WithMessage("Ingrese su usuario o correo electrónico.")
            .MaximumLength(UserValidationRules.EmailMaxLength).WithMessage("El usuario no puede exceder {MaxLength} caracteres.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Ingrese su contraseña.")
            .MaximumLength(UserValidationRules.PasswordMaxLength).WithMessage("La contraseña no puede exceder {MaxLength} caracteres.");
    }
}

internal sealed class LoginHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentidadDbContext db,
    ILogger<LoginHandler> logger) : IHandler
{
    private static readonly Lazy<string> HashFicticio = new(() =>
        new PasswordHasher<ApplicationUser>().HashPassword(new ApplicationUser(), Guid.NewGuid().ToString()));

    public async Task<Result<CurrentUserResponse>> HandleAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var login = request.UserNameOrEmail.Trim();
        var user = await userManager.FindByNameAsync(login)
            ?? (login.Contains('@') ? await userManager.FindByEmailAsync(login) : null);

        if (user is null)
        {
            IgualarTiempoDeRespuesta(request.Password);
            return AuthErrors.InvalidCredentials;
        }

        // Verifica la contraseña con Identity y cuenta los intentos fallidos para el bloqueo temporal.
        var resultado = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (resultado.IsLockedOut)
        {
            IgualarTiempoDeRespuesta(request.Password);
            logger.LogWarning("Inicio de sesión rechazado: la cuenta {UserId} está bloqueada.", user.Id);
            return AuthErrors.InvalidCredentials;
        }

        if (!resultado.Succeeded)
        {
            logger.LogInformation("Inicio de sesión fallido para la cuenta {UserId}.", user.Id);
            return AuthErrors.InvalidCredentials;
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Inicio de sesión rechazado: la cuenta {UserId} está desactivada.", user.Id);
            return AuthErrors.InvalidCredentials;
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        logger.LogInformation("Sesión iniciada por la cuenta {UserId}.", user.Id);

        return await db.GetSessionAsync(user.Id, cancellationToken) ?? (Result<CurrentUserResponse>)AuthErrors.InvalidCredentials;
    }

    /// <summary>
    /// Cuando no se verifica una contraseña real (cuenta inexistente o bloqueada) se calcula un hash ficticio
    /// para que el tiempo de respuesta no revele si la cuenta existe.
    /// </summary>
    private void IgualarTiempoDeRespuesta(string password) =>
        userManager.PasswordHasher.VerifyHashedPassword(new ApplicationUser(), HashFicticio.Value, password);
}

internal static class LoginEndpoint
{
    public static void MapLogin(this IEndpointRouteBuilder auth) =>
        auth.MapPost("/login", async (LoginRequest request, LoginHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToOk())
            .AllowAnonymous()
            .RequireRateLimiting(IdentityConfiguration.LoginRateLimitPolicy)
            .WithRequestValidation<LoginRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
}
